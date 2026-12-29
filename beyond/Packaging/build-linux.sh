#!/usr/bin/env bash
# Package Cromaleta for Linux: tar.gz, AppImage, .deb and .rpm.
# Usage: bash beyond/Packaging/build-linux.sh <x64|arm64>
set -euo pipefail

SCRIPT_DIR=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
ROOT=$(CDPATH= cd -- "$SCRIPT_DIR/../.." && pwd)
# shellcheck source=common.sh
. "$SCRIPT_DIR/common.sh"

usage() {
  printf 'usage: %s <x64|arm64>\n' "$0" >&2
  exit 2
}

[ "$#" -eq 1 ] || usage
ARCH="$1"
case "$ARCH" in
  x64)
    DEB_ARCH=amd64
    RPM_ARCH=x86_64
    APPIMAGE_ARCH=x86_64
    RUNTIME_ASSET=runtime-x86_64
    RUNTIME_SHA=2fca8b443c92510f1483a883f60061ad09b46b978b2631c807cd873a47ec260d
    ;;
  arm64)
    DEB_ARCH=arm64
    RPM_ARCH=aarch64
    APPIMAGE_ARCH=aarch64
    RUNTIME_ASSET=runtime-aarch64
    RUNTIME_SHA=00cbdfcf917cc6c0ff6d3347d59e0ca1f7f45a6df1a428a0d6d8a78664d87444
    ;;
  *) usage ;;
esac

[ "$(uname -s)" = Linux ] || die "build-linux.sh must run on Linux"
check_cmd dotnet python3 tar gzip ar rpmbuild rpm curl
command -v sha256sum >/dev/null 2>&1 || die "Required command not found: sha256sum"

HOST_ARCH=$(uname -m)
case "$HOST_ARCH" in
  x86_64|amd64)
    AIT_ASSET=appimagetool-x86_64.AppImage
    AIT_SHA=ed4ce84f0d9caff66f50bcca6ff6f35aae54ce8135408b3fa33abfc3cb384eb0
    AIT_CACHE_SUFFIX=
    ;;
  aarch64|arm64)
    AIT_ASSET=appimagetool-aarch64.AppImage
    AIT_SHA=f0837e7448a0c1e4e650a93bb3e85802546e60654ef287576f46c71c126a9158
    AIT_CACHE_SUFFIX=-aarch64
    ;;
  *) die "Unsupported host architecture: $HOST_ARCH" ;;
esac

export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=true
export SOURCE_DATE_EPOCH
SOURCE_DATE_EPOCH=$(source_date_epoch "$ROOT")

VERSION=$(read_version "$ROOT")
RID="linux-$ARCH"
OUT="${OUT_DIR:-$ROOT/artifacts/beyond}"
mkdir -p "$OUT"

WORK=$(mktemp -d "${TMPDIR:-/tmp}/cromaleta-linux-${ARCH}.XXXXXX")
cleanup() {
  restore_locks "$WORK/lockbackup"
  rm -rf "$WORK"
}
trap cleanup EXIT

backup_locks "$WORK/lockbackup"

STAGE="$WORK/root"
APP_DIR="$STAGE/opt/cromaleta"
DOC_DIR="$STAGE/usr/share/doc/cromaleta"
mkdir -p "$APP_DIR" "$DOC_DIR/licenses"

publish_rid "beyond/App/App.csproj" "$RID" "$APP_DIR"
[ -f "$APP_DIR/Cromaleta" ] || die "Published App executable 'Cromaleta' is missing"
[ -f "$APP_DIR/Cromaleta.dll" ] || die "Published Cromaleta.dll is missing"

HAVE_CLI=0
if [ -f "$ROOT/beyond/Cli/Cli.csproj" ]; then
  publish_rid "beyond/Cli/Cli.csproj" "$RID" "$APP_DIR"
  [ -f "$APP_DIR/cromactl" ] || die "Published CLI executable 'cromactl' is missing"
  HAVE_CLI=1
else
  warn "beyond/Cli/Cli.csproj not found; omitting cromactl and /usr/bin/cromactl from these Linux packages"
fi

normalize_publish "$APP_DIR"

# File manager extensions, built beforehand by beyond/FileManagers/build.sh in an older system for compatibility.
EXTENSIONS="${EXTENSIONS_DIR:-$ROOT/artifacts/beyond-extensions/$ARCH}"
MANAGERS="nautilus/extensions-4/nautilus-cromaleta.so nemo/extensions-3.0/nemo-cromaleta.so caja/extensions-2.0/caja-cromaleta.so thunarx-3/thunar-cromaleta.so"
mkdir -p "$APP_DIR/extensions"
for link in $MANAGERS; do
  [ -f "$EXTENSIONS/${link##*/}" ] || die "Missing $EXTENSIONS/${link##*/}. Run beyond/FileManagers/build.sh first."
  install -m 755 "$EXTENSIONS/${link##*/}" "$APP_DIR/extensions/${link##*/}"
done
install -m 755 "$ROOT/beyond/FileManagers/cromaleta-thumbnailer" "$APP_DIR/cromaleta-thumbnailer"
# Each distribution keeps its libraries in another folder. A link costs nothing where the manager is not installed.
link_extensions() { # <root> <library folder>
  for link in $MANAGERS; do
    mkdir -p "$1/$2/${link%/*}"
    ln -s "/opt/cromaleta/extensions/${link##*/}" "$1/$2/$link"
  done
}

cp "$ROOT/LICENSE" "$DOC_DIR/LICENSE"
cp "$ROOT/THIRD_PARTY.md" "$DOC_DIR/THIRD_PARTY.md"
copy_runtime_licenses "$APP_DIR" "$RID" "$DOC_DIR/licenses"

extract_hicolor "$ROOT/src/Studio.App/Brand.ico" "$STAGE" "$WORK/icons"

mkdir -p "$STAGE/usr/bin" "$STAGE/usr/share/applications" "$STAGE/usr/share/metainfo"
DESKTOP_NAME=io.github.sleepyyhctrr.cromaleta.desktop
METAINFO_NAME=io.github.sleepyyhctrr.cromaleta.metainfo.xml
mkdir -p "$STAGE/usr/share/thumbnailers"
install -m 644 "$ROOT/beyond/FileManagers/cromaleta.thumbnailer" "$STAGE/usr/share/thumbnailers/cromaleta.thumbnailer"
install -m 644 "$SCRIPT_DIR/linux/$DESKTOP_NAME" "$STAGE/usr/share/applications/$DESKTOP_NAME"
sed "s/@VERSION@/$VERSION/g" "$SCRIPT_DIR/linux/$METAINFO_NAME.in" > "$STAGE/usr/share/metainfo/$METAINFO_NAME"
chmod 644 "$STAGE/usr/share/metainfo/$METAINFO_NAME"

ln -s /opt/cromaleta/Cromaleta "$STAGE/usr/bin/cromaleta"
if [ "$HAVE_CLI" = 1 ]; then
  ln -s /opt/cromaleta/cromactl "$STAGE/usr/bin/cromactl"
fi

# Normalize directory/file modes outside the already-normalized app directory.
find "$STAGE" -type d -exec chmod 755 {} +
find "$STAGE/usr" -type f -exec chmod 644 {} +

# --- tar.gz (root filesystem tree, root:root, deterministic ordering) ---
TARBALL="$OUT/Cromaleta-$VERSION-linux-$ARCH.tar.gz"
info "Creating $TARBALL"
rm -f "$TARBALL"
(
  cd "$STAGE"
  tar --sort=name --owner=0 --group=0 --numeric-owner \
    --mtime="@$SOURCE_DATE_EPOCH" -cf - opt usr | gzip -9n > "$TARBALL"
)

# --- AppImage ---
build_appimage() {
  local appdir="$WORK/AppDir" cache toolcache tool runtime appimage
  rm -rf "$appdir"
  mkdir -p "$appdir/usr"
  cp -a "$STAGE/opt" "$appdir/opt"
  rm -rf "$appdir/opt/cromaleta/extensions" "$appdir/opt/cromaleta/cromaleta-thumbnailer"
  cp -a "$STAGE/usr/share" "$appdir/usr/share"
  rm -rf "$appdir/usr/share/thumbnailers"
  cp "$STAGE/usr/share/applications/$DESKTOP_NAME" "$appdir/$DESKTOP_NAME"
  cp "$WORK/icons/256.png" "$appdir/io.github.sleepyyhctrr.cromaleta.png"
  cat > "$appdir/AppRun" <<'EOF'
#!/bin/sh
APPDIR="${APPDIR:-$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)}"
export APPDIR
exec "$APPDIR/opt/cromaleta/Cromaleta" "$@"
EOF
  chmod 755 "$appdir/AppRun"

  cache="${XDG_CACHE_HOME:-$HOME/.cache}/cromaleta-packaging"
  toolcache="$cache/appimagetool-1.9.1$AIT_CACHE_SUFFIX"
  tool="$toolcache/$AIT_ASSET"
  fetch_verified \
    "https://github.com/AppImage/appimagetool/releases/download/1.9.1/$AIT_ASSET" \
    "$tool" "$AIT_SHA"
  if [ ! -x "$toolcache/squashfs-root/AppRun" ]; then
    chmod +x "$tool"
    (cd "$toolcache" && rm -rf squashfs-root && "$tool" --appimage-extract >/dev/null)
  fi
  runtime="$cache/type2-runtime-20251108/$RUNTIME_ASSET"
  fetch_verified \
    "https://github.com/AppImage/type2-runtime/releases/download/20251108/$RUNTIME_ASSET" \
    "$runtime" "$RUNTIME_SHA"

  appimage="$OUT/Cromaleta-$VERSION-linux-$ARCH.AppImage"
  info "Creating $appimage"
  rm -f "$appimage"
  local log
  log=$(ARCH="$APPIMAGE_ARCH" "$toolcache/squashfs-root/AppRun" \
    --runtime-file "$runtime" --mksquashfs-opt -all-root "$appdir" "$appimage" 2>&1)
  printf '%s\n' "$log"
  if ! printf '%s\n' "$log" | grep -q 'Number of uids 1'; then
    die "AppImage was not built with root-owned payload"
  fi
  chmod 755 "$appimage"
}
build_appimage

# --- .deb (created with ar + tar so dpkg-deb is not required) ---
build_deb() {
  local w="$WORK/deb" out="$OUT/Cromaleta-$VERSION-linux-$ARCH.deb"
  local installed
  rm -rf "$w"
  mkdir -p "$w/control"
  local tree="$w/tree"
  cp -a "$STAGE" "$tree"
  link_extensions "$tree" "usr/lib/$([ "$ARCH" = x64 ] && echo x86_64 || echo aarch64)-linux-gnu"
  installed=$(du -sk "$STAGE" | awk '{print $1}')
  cat > "$w/control/control" <<EOF
Package: cromaleta
Version: $VERSION
Architecture: $DEB_ARCH
Maintainer: Cromaleta contributors <sleepyyhctrr@users.noreply.github.com>
Installed-Size: $installed
Depends: libc6, libgcc-s1, libstdc++6, libicu72 | libicu74 | libicu76 | libicu77, libfontconfig1, libx11-6, libice6, libsm6, libssl3t64 | libssl3
Section: graphics
Priority: optional
Homepage: https://github.com/sleepyyhctrr/cromaleta
Description: Customize folder icons locally
 Cromaleta customizes folder icons locally without moving or modifying
 folder contents. Every change can be undone exactly.
EOF
  (
    cd "$STAGE"
    find . -type f -printf '%P\0' | LC_ALL=C sort -z | xargs -0 md5sum
  ) > "$w/control/md5sums"
  printf '2.0\n' > "$w/debian-binary"
  (
    cd "$w/control"
    tar --sort=name --owner=0 --group=0 --numeric-owner \
      --mtime="@$SOURCE_DATE_EPOCH" -cf - control md5sums | gzip -9n > "$w/control.tar.gz"
  )
  (
    cd "$tree"
    tar --sort=name --owner=0 --group=0 --numeric-owner \
      --mtime="@$SOURCE_DATE_EPOCH" -cf - opt usr | gzip -9n > "$w/data.tar.gz"
  )
  info "Creating $out"
  rm -f "$out"
  (cd "$w" && ar rcD "$out" debian-binary control.tar.gz data.tar.gz)
  chmod 644 "$out"
}
build_deb

# --- .rpm ---
build_rpm() {
  local w="$WORK/rpmbuild" spec="$WORK/cromaleta.spec" out="$OUT/Cromaleta-$VERSION-linux-$ARCH.rpm"
  local built tree="$w/tree"
  rm -rf "$w"
  mkdir -p "$w"
  cp -a "$STAGE" "$tree"
  link_extensions "$tree" usr/lib64
  {
    cat <<EOF
Name: cromaleta
Version: $VERSION
Release: 1
Summary: Customize folder icons locally
License: MIT
URL: https://github.com/sleepyyhctrr/cromaleta
BuildArch: $RPM_ARCH
AutoReqProv: no
Requires: glibc, libgcc, libstdc++, libicu, fontconfig, libX11, libICE, libSM, openssl-libs
%global debug_package %{nil}
%global __os_install_post %{nil}
%global _build_id_links none

%description
Cromaleta customizes folder icons locally without moving or modifying
folder contents. Every change can be undone exactly.

%prep
# Prebuilt payload is staged by build-linux.sh.

%install
rm -rf %{buildroot}
mkdir -p %{buildroot}
cp -a %{stage_root}/. %{buildroot}/

%files
%defattr(-,root,root,-)
/opt/cromaleta
/usr/bin/cromaleta
EOF
    if [ "$HAVE_CLI" = 1 ]; then
      printf '/usr/bin/cromactl\n'
    fi
    cat <<EOF
/usr/share/applications/$DESKTOP_NAME
/usr/share/icons/hicolor
/usr/share/metainfo/$METAINFO_NAME
/usr/share/doc/cromaleta
/usr/share/thumbnailers/cromaleta.thumbnailer
EOF
    for link in $MANAGERS; do printf '/usr/lib64/%s\n' "$link"; done
  } > "$spec"
  info "Creating $out"
  rpmbuild -bb --quiet \
    --define "_topdir $w" \
    --define "_rpmdir $w/RPMS" \
    --define "stage_root $tree" \
    "$spec"
  built=$(find "$w/RPMS" -type f -name '*.rpm' | head -n 1)
  [ -n "$built" ] || die "rpmbuild did not produce an .rpm"
  cp "$built" "$out"
  chmod 644 "$out"
}
build_rpm

write_checksums "$OUT"
info "Linux $ARCH packages:"
cat "$OUT/SHA256SUMS.txt"
