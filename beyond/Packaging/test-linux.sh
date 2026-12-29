#!/usr/bin/env bash
# Inspect the Linux packages produced by build-linux.sh.
# Usage: bash beyond/Packaging/test-linux.sh [x64|arm64]
set -euo pipefail

SCRIPT_DIR=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
ROOT=$(CDPATH= cd -- "$SCRIPT_DIR/../.." && pwd)
# shellcheck source=common.sh
. "$SCRIPT_DIR/common.sh"

ARCH="${1:-x64}"
case "$ARCH" in
  x64)
    DEB_ARCH=amd64
    RPM_ARCH=x86_64
    ELF_MACHINE=62
    ;;
  arm64)
    DEB_ARCH=arm64
    RPM_ARCH=aarch64
    ELF_MACHINE=183
    ;;
  *)
    printf 'usage: %s [x64|arm64]\n' "$0" >&2
    exit 2
    ;;
esac

[ "$(uname -s)" = Linux ] || die "test-linux.sh must run on Linux"
check_cmd python3 tar ar rpm rpm2cpio sha256sum

VERSION=$(read_version "$ROOT")
OUT="${OUT_DIR:-$ROOT/artifacts/beyond}"
TARBALL="$OUT/Cromaleta-$VERSION-linux-$ARCH.tar.gz"
APPIMAGE="$OUT/Cromaleta-$VERSION-linux-$ARCH.AppImage"
DEB="$OUT/Cromaleta-$VERSION-linux-$ARCH.deb"
RPM="$OUT/Cromaleta-$VERSION-linux-$ARCH.rpm"
DESKTOP_NAME=io.github.sleepyyhctrr.cromaleta.desktop
METAINFO_NAME=io.github.sleepyyhctrr.cromaleta.metainfo.xml
ICON_NAME=io.github.sleepyyhctrr.cromaleta.png

FAILURES=0
CHECKS=0
fail() {
  printf 'FAIL: %s\n' "$*" >&2
  FAILURES=$((FAILURES + 1))
}
ok() {
  CHECKS=$((CHECKS + 1))
  printf '  ok: %s\n' "$*"
}
note() {
  printf '  note: %s\n' "$*"
}

for f in "$TARBALL" "$APPIMAGE" "$DEB" "$RPM"; do
  [ -f "$f" ] || die "Missing artifact: $f"
done

WORK=$(mktemp -d "${TMPDIR:-/tmp}/cromaleta-test-${ARCH}.XXXXXX")
trap 'rm -rf "$WORK"' EXIT

# Verify that the archive/package payload is owned by root:root and has no PDB.
check_tar_archive_owner() {
  local label="$1" archive="$2" listing owners bad
  listing=$(tar --numeric-owner -tvzf "$archive")
  owners=$(printf '%s\n' "$listing" | awk '{print $2}' | LC_ALL=C sort -u)
  if [ "$owners" = "0/0" ]; then
    ok "$label: archive entries are root:root"
  else
    fail "$label: archive owners are not only 0/0: $owners"
  fi
  if printf '%s\n' "$listing" | grep -qE '\.pdb$'; then
    fail "$label: archive contains PDB files"
  else
    ok "$label: no PDB files in archive"
  fi
  if printf '%s\n' "$listing" | awk '{print $6}' | grep -qE '^/|(^|/)\.\.(/|$)'; then
    fail "$label: archive contains absolute or parent-relative paths"
  else
    ok "$label: archive paths are relative"
  fi
  bad=$(printf '%s\n' "$listing" | awk '$1 !~ /^[-dl]/ {print $1}' || true)
  [ -z "$bad" ] || fail "$label: unexpected tar entry types: $bad"
}

check_modes() {
  local label="$1" root="$2" desktop="$3" metainfo="$4" allow_usr_bin="$5" allow_appimage_root="$6"
  local idx
  for size in 16 24 32 48 64 96 128 256; do
    local icon="$root/usr/share/icons/hicolor/${size}x${size}/apps/$ICON_NAME"
    if [ -f "$icon" ]; then
      ok "$label: icon ${size}x${size} present"
    else
      fail "$label: missing icon ${size}x${size} ($icon)"
      continue
    fi
    if [ "$(stat -c %a "$icon")" != 644 ]; then
      fail "$label: icon ${size}x${size} mode $(stat -c %a "$icon"), expected 644"
    fi
    if ! python3 - "$icon" "$size" <<'PY'
import struct, sys
blob = open(sys.argv[1], 'rb').read(33)
want = int(sys.argv[2])
if blob[:8] != b'\x89PNG\r\n\x1a\n':
    raise SystemExit(1)
w, h = struct.unpack_from('>II', blob, 16)
if w != want or h != want:
    raise SystemExit(1)
PY
    then
      fail "$label: icon ${size}x${size} is not a ${size}x${size} PNG"
    fi
  done

  local desktop_ok=1
  [ -f "$desktop" ] || { fail "$label: missing desktop file $desktop"; desktop_ok=0; }
  if [ "$desktop_ok" = 1 ]; then
    if command -v desktop-file-validate >/dev/null 2>&1; then
      local dfv_out=""
      if dfv_out=$(desktop-file-validate "$desktop" 2>&1); then
        ok "$label: desktop-file-validate passed"
        [ -z "$dfv_out" ] || printf '       %s\n' "$dfv_out"
      else
        fail "$label: desktop-file-validate failed: $dfv_out"
      fi
    else
      note "$label: desktop-file-validate not installed; skipped"
    fi
    grep -qx 'Name=Cromaleta' "$desktop" || fail "$label: desktop Name missing"
    grep -q '^Comment=.' "$desktop" || fail "$label: desktop Comment (English) missing"
    grep -q '^Comment\[es\]=.' "$desktop" || fail "$label: desktop Comment[es] missing"
    grep -q '^Comment\[zh_CN\]=.' "$desktop" || fail "$label: desktop Comment[zh_CN] missing"
    grep -qx 'Categories=Utility;Graphics;' "$desktop" || fail "$label: desktop Categories mismatch"
    # Claiming folders would make Cromaleta the default file manager on minimal desktops.
    ! grep -q '^MimeType=' "$desktop" || fail "$label: desktop must not claim folders"
    grep -qx 'Exec=cromaleta %F' "$desktop" || fail "$label: desktop Exec mismatch"
    grep -qx 'StartupWMClass=Cromaleta' "$desktop" || fail "$label: desktop StartupWMClass mismatch"
    if grep -qi '^InitialPreference' "$desktop"; then
      fail "$label: desktop file sets InitialPreference"
    else
      ok "$label: desktop file does not set InitialPreference"
    fi
  fi

  if [ -f "$metainfo" ]; then
    grep -q '<id>io.github.sleepyyhctrr.cromaleta</id>' "$metainfo" || fail "$label: metainfo id missing"
    grep -q "<release version=\"$VERSION\"" "$metainfo" || fail "$label: metainfo version $VERSION missing"
    if command -v appstreamcli >/dev/null 2>&1; then
      local asc_out=""
      if asc_out=$(appstreamcli validate --no-net "$metainfo" 2>&1); then
        ok "$label: appstreamcli validate passed"
      else
        fail "$label: appstreamcli validate failed: $asc_out"
      fi
    else
      note "$label: appstreamcli not installed; skipped"
    fi
  else
    fail "$label: missing metainfo $metainfo"
  fi

  if find "$root" -name 'mimeapps.list' | grep -q .; then
    fail "$label: package contains mimeapps.list"
  else
    ok "$label: does not ship mimeapps.list"
  fi
  if find "$root" -name '*.pdb' | grep -q .; then
    fail "$label: extracted tree contains PDB files"
  else
    ok "$label: extracted tree has no PDB files"
  fi

  local app="$root/opt/cromaleta/Cromaleta"
  if [ -f "$app" ]; then
    [ -x "$app" ] || fail "$label: /opt/cromaleta/Cromaleta is not executable"
    [ -f "$root/opt/cromaleta/Cromaleta.dll" ] || fail "$label: Cromaleta.dll missing"
    [ -f "$root/opt/cromaleta/Cromaleta.runtimeconfig.json" ] || fail "$label: runtimeconfig.json missing"
    ok "$label: application files present"
  else
    fail "$label: missing /opt/cromaleta/Cromaleta"
  fi

  if [ -e "$root/opt/cromaleta/cromactl" ]; then
    [ -x "$root/opt/cromaleta/cromactl" ] || fail "$label: cromactl is not executable"
    [ -f "$root/opt/cromaleta/cromactl.dll" ] || fail "$label: cromactl.dll missing"
    if [ "$allow_usr_bin" = yes ]; then
      if [ -L "$root/usr/bin/cromactl" ] && [ "$(readlink "$root/usr/bin/cromactl")" = /opt/cromaleta/cromactl ]; then
        ok "$label: /usr/bin/cromactl symlink"
      else
        fail "$label: /usr/bin/cromactl symlink missing or wrong"
      fi
    fi
  else
    note "$label: cromactl is not bundled (beyond/Cli/Cli.csproj was absent at build time)"
  fi
  if [ "$allow_usr_bin" = yes ]; then
    if [ -L "$root/usr/bin/cromaleta" ] && [ "$(readlink "$root/usr/bin/cromaleta")" = /opt/cromaleta/Cromaleta ]; then
      ok "$label: /usr/bin/cromaleta symlink"
    else
      fail "$label: /usr/bin/cromaleta symlink missing or wrong"
    fi
  fi

  for doc in LICENSE THIRD_PARTY.md licenses/Microsoft.NETCore.App-LICENSE.TXT licenses/Microsoft.NETCore.App-THIRD-PARTY-NOTICES.TXT; do
    if [ -f "$root/usr/share/doc/cromaleta/$doc" ]; then
      ok "$label: doc $doc present"
    else
      fail "$label: missing doc /usr/share/doc/cromaleta/$doc"
    fi
  done

  # Modes and unexpected symlinks.
  local entry mode type rel expect
  while IFS= read -r -d '' entry; do
    rel="${entry#"$root"/}"
    mode=$(stat -c %a "$entry")
    if [ -d "$entry" ]; then
      [ "$mode" = 755 ] || fail "$label: directory $rel has mode $mode"
      continue
    fi
    if [ -L "$entry" ]; then
      case "$rel" in
        usr/bin/cromaleta|usr/bin/cromactl) ;;
        usr/lib*/nautilus-cromaleta.so|usr/lib*/nemo-cromaleta.so|usr/lib*/caja-cromaleta.so|usr/lib*/thunar-cromaleta.so)
          [ -f "$root$(readlink "$root/$rel")" ] || fail "$label: broken link $rel" ;;
        .DirIcon) [ "$allow_appimage_root" = yes ] || fail "$label: unexpected symlink $rel" ;;
        *) fail "$label: unexpected symlink $rel" ;;
      esac
      continue
    fi
    [ -f "$entry" ] || continue
    expect=644
    case "$rel" in
      opt/cromaleta/Cromaleta|opt/cromaleta/cromactl|opt/cromaleta/createdump|opt/cromaleta/cromaleta-thumbnailer) expect=755 ;;
      opt/cromaleta/*.so|opt/cromaleta/*.so.*|opt/cromaleta/*.dylib) expect=755 ;;
      AppRun) [ "$allow_appimage_root" = yes ] && expect=755 ;;
    esac
    if [ "$mode" != "$expect" ]; then
      fail "$label: file $rel has mode $mode, expected $expect"
    fi
  done < <(find "$root" -print0)
  ok "$label: permissions inspected"
}

# --- SHA256SUMS.txt ---
printf '== SHA256SUMS.txt\n'
if [ -f "$OUT/SHA256SUMS.txt" ]; then
  if (cd "$OUT" && sha256sum -c SHA256SUMS.txt >/dev/null); then
    ok "SHA256SUMS.txt matches all listed artifacts"
  else
    fail "SHA256SUMS.txt verification failed"
  fi
  for f in "$TARBALL" "$APPIMAGE" "$DEB" "$RPM"; do
    if grep -q "  $(basename "$f")\$" "$OUT/SHA256SUMS.txt"; then
      ok "SHA256SUMS.txt lists $(basename "$f")"
    else
      fail "SHA256SUMS.txt does not list $(basename "$f")"
    fi
  done
else
  fail "SHA256SUMS.txt missing in $OUT"
fi

# --- tar.gz ---
printf '== tar.gz (%s)\n' "$(basename "$TARBALL")"
check_tar_archive_owner "tar.gz" "$TARBALL"
mkdir -p "$WORK/tar"
tar -xzf "$TARBALL" -C "$WORK/tar"
check_modes "tar.gz" "$WORK/tar" \
  "$WORK/tar/usr/share/applications/$DESKTOP_NAME" \
  "$WORK/tar/usr/share/metainfo/$METAINFO_NAME" yes no

# --- .deb ---
printf '== deb (%s)\n' "$(basename "$DEB")"
DEB_WORK="$WORK/deb"
mkdir -p "$DEB_WORK/control" "$DEB_WORK/root" "$DEB_WORK/meta"
if (cd "$DEB_WORK/meta" && ar x "$DEB" && [ -f debian-binary ] && [ -f control.tar.gz ] && [ -f data.tar.gz ]); then
  ok "deb: ar archive has debian-binary, control.tar.gz, data.tar.gz"
  [ "$(cat "$DEB_WORK/meta/debian-binary")" = "2.0" ] && ok "deb: format version 2.0" || fail "deb: bad debian-binary"
  members=$(cd "$DEB_WORK/meta" && ar t "$DEB" | LC_ALL=C sort | tr '\n' ' ')
  [ "$members" = "control.tar.gz data.tar.gz debian-binary " ] || fail "deb: unexpected ar members: $members"
  check_tar_archive_owner "deb control" "$DEB_WORK/meta/control.tar.gz"
  check_tar_archive_owner "deb data" "$DEB_WORK/meta/data.tar.gz"
  tar -xzf "$DEB_WORK/meta/control.tar.gz" -C "$DEB_WORK/control"
  tar -xzf "$DEB_WORK/meta/data.tar.gz" -C "$DEB_WORK/root"
  control="$DEB_WORK/control/control"
  grep -qx 'Package: cromaleta' "$control" || fail "deb: Package field wrong"
  grep -qx "Version: $VERSION" "$control" || fail "deb: Version field wrong"
  grep -qx "Architecture: $DEB_ARCH" "$control" || fail "deb: Architecture field wrong"
  deps=$(sed -n 's/^Depends: //p' "$control")
  printf '%s\n' "$deps" | grep -qi 'libicu' || fail "deb: Depends lacks libicu"
  printf '%s\n' "$deps" | grep -qi 'libfontconfig' || fail "deb: Depends lacks libfontconfig"
  printf '%s\n' "$deps" | grep -qi 'libx11' || fail "deb: Depends lacks libx11"
  printf '%s\n' "$deps" | grep -qi 'libice' || fail "deb: Depends lacks libice"
  printf '%s\n' "$deps" | grep -qi 'libsm' || fail "deb: Depends lacks libsm"
  if printf '%s\n' "$deps" | grep -qi 'gtk'; then
    fail "deb: Depends mentions GTK: $deps"
  else
    ok "deb: minimal dependencies without GTK ($deps)"
  fi
  if (cd "$DEB_WORK/root" && md5sum -c "$DEB_WORK/control/md5sums" --quiet); then
    ok "deb: md5sums match payload"
  else
    fail "deb: md5sums do not match payload"
  fi
  check_modes "deb" "$DEB_WORK/root" \
    "$DEB_WORK/root/usr/share/applications/$DESKTOP_NAME" \
    "$DEB_WORK/root/usr/share/metainfo/$METAINFO_NAME" yes no
else
  fail "deb: could not extract ar archive"
fi

# --- .rpm ---
printf '== rpm (%s)\n' "$(basename "$RPM")"
rpm_name=$(rpm -qp --qf '%{NAME}' "$RPM")
rpm_ver=$(rpm -qp --qf '%{VERSION}' "$RPM")
rpm_arch=$(rpm -qp --qf '%{ARCH}' "$RPM")
[ "$rpm_name" = cromaleta ] && ok "rpm: name cromaleta" || fail "rpm: name is $rpm_name"
[ "$rpm_ver" = "$VERSION" ] && ok "rpm: version $VERSION" || fail "rpm: version is $rpm_ver"
[ "$rpm_arch" = "$RPM_ARCH" ] && ok "rpm: arch $RPM_ARCH" || fail "rpm: arch is $rpm_arch"
requires=$(rpm -qp --requires "$RPM")
for dep in libicu fontconfig libx11 libice libsm; do
  printf '%s\n' "$requires" | grep -qi "^$dep" || fail "rpm: Requires lacks $dep"
done
if printf '%s\n' "$requires" | grep -qi 'gtk'; then
  fail "rpm: Requires mentions GTK"
else
  ok "rpm: minimal dependencies without GTK"
fi
if printf '%s\n' "$requires" | grep -qi 'lttng'; then
  fail "rpm: Requires leaks bundled-only lttng soname"
fi
rpm_owners=$(rpm -qp --qf '[%{FILEUSERNAME}:%{FILEGROUPNAME}\n]' "$RPM" | LC_ALL=C sort -u)
if [ "$rpm_owners" = "root:root" ]; then
  ok "rpm: every entry is owned by root:root"
else
  fail "rpm: unexpected owners: $rpm_owners"
fi
rpm_files=$(rpm -qp --qf '[%{FILENAMES}\n]' "$RPM")
if printf '%s\n' "$rpm_files" | grep -qE '\.pdb$|mimeapps\.list$'; then
  fail "rpm: contains PDB or mimeapps.list"
else
  ok "rpm: no PDB or mimeapps.list"
fi
for required in /opt/cromaleta/Cromaleta /usr/bin/cromaleta \
  "/usr/share/applications/$DESKTOP_NAME" \
  "/usr/share/metainfo/$METAINFO_NAME" \
  "/usr/share/icons/hicolor/256x256/apps/$ICON_NAME"; do
  printf '%s\n' "$rpm_files" | grep -qx "$required" || fail "rpm: missing $required"
done
RPM_ROOT="$WORK/rpm/root"
mkdir -p "$RPM_ROOT"
rpm2cpio "$RPM" > "$WORK/rpm.cpio"
if python3 - "$RPM_ROOT" "$WORK/rpm.cpio" <<'PY'
import os, stat, sys

dest = sys.argv[1]
stream = open(sys.argv[2], 'rb')
os.makedirs(dest, exist_ok=True)
while True:
    hdr = stream.read(110)
    if not hdr:
        break
    if len(hdr) != 110 or hdr[:6] not in (b'070701', b'070702'):
        raise SystemExit('bad cpio header')
    fields = [int(hdr[6 + 8 * i:14 + 8 * i], 16) for i in range(13)]
    mode, filesize, namesize = fields[1], fields[6], fields[11]
    name = stream.read(namesize)[:-1].decode('utf-8', 'surrogateescape')
    read = 110 + namesize
    stream.read((-read) % 4)
    data = stream.read(filesize)
    stream.read((-filesize) % 4)
    if name == 'TRAILER!!!':
        break
    rel = os.path.normpath(name.lstrip('/'))
    if rel in ('.', '') or rel.startswith('..'):
        continue
    target = os.path.join(dest, rel)
    parent = os.path.dirname(target)
    if parent:
        os.makedirs(parent, exist_ok=True)
    if stat.S_ISDIR(mode):
        os.makedirs(target, exist_ok=True)
        os.chmod(target, mode & 0o7777)
    elif stat.S_ISLNK(mode):
        if os.path.lexists(target):
            os.unlink(target)
        os.symlink(data.decode('utf-8'), target)
    elif stat.S_ISREG(mode):
        with open(target, 'wb') as fh:
            fh.write(data)
        os.chmod(target, mode & 0o7777)
PY
then
  ok "rpm: payload extracted"
else
  fail "rpm: payload extraction failed"
fi
if [ -L "$RPM_ROOT/usr/bin/cromaleta" ] && [ "$(readlink "$RPM_ROOT/usr/bin/cromaleta")" = /opt/cromaleta/Cromaleta ]; then
  ok "rpm: /usr/bin/cromaleta is a symlink to /opt/cromaleta/Cromaleta"
else
  fail "rpm: /usr/bin/cromaleta missing or not a symlink"
fi
check_modes "rpm" "$RPM_ROOT" \
  "$RPM_ROOT/usr/share/applications/$DESKTOP_NAME" \
  "$RPM_ROOT/usr/share/metainfo/$METAINFO_NAME" yes no

# --- AppImage ---
printf '== AppImage (%s)\n' "$(basename "$APPIMAGE")"
if python3 - "$APPIMAGE" "$ELF_MACHINE" <<'PY'
import struct, sys
path, want_machine = sys.argv[1], int(sys.argv[2])
with open(path, 'rb') as fh:
    head = fh.read(64)
if head[:4] != b'\x7fELF' or head[4] != 2:
    raise SystemExit('not a 64-bit ELF')
if head[8:11] != b'AI\x02':
    raise SystemExit('missing AppImage type-2 magic')
machine = struct.unpack_from('<H', head, 18)[0]
if machine != want_machine:
    raise SystemExit(f'ELF machine {machine}, expected {want_machine}')
PY
then
  ok "AppImage: ELF type 2 with expected architecture"
else
  fail "AppImage: ELF header/type/architecture check failed"
fi
if python3 - "$APPIMAGE" <<'PY'
import ctypes, lzma, struct, sys, zlib

path = sys.argv[1]
with open(path, 'rb') as fh:
    data = fh.read()
idx = 0
sb = None
while True:
    idx = data.find(b'hsqs', idx)
    if idx < 0:
        break
    if idx + 96 <= len(data):
        magic, inodes, mkfs, block_size, frags, comp, block_log, flags, no_ids, major, minor = \
            struct.unpack_from('<IIIIIHHHHHH', data, idx)
        if major == 4 and minor == 0 and 4096 <= block_size <= (1 << 20) and not (block_size & (block_size - 1)):
            sb = (idx, comp, no_ids)
            break
    idx += 1
if sb is None:
    raise SystemExit('squashfs superblock not found')
off, comp, no_ids = sb
if no_ids != 1:
    raise SystemExit(f'squashfs has {no_ids} uid/gid ids, expected 1 (root only)')
id_table_start = struct.unpack_from('<Q', data, off + 48)[0]
block_ptr = struct.unpack_from('<Q', data, off + id_table_start)[0]
pos = off + block_ptr
header = struct.unpack_from('<H', data, pos)[0]
size = header & 0x7fff
raw = data[pos + 2:pos + 2 + size]
if header & 0x8000:
    out = raw
elif comp == 1:
    out = zlib.decompress(raw)
elif comp == 4:
    out = lzma.decompress(raw)
elif comp == 6:
    lib = ctypes.CDLL('libzstd.so.1')
    lib.ZSTD_decompress.argtypes = [ctypes.c_void_p, ctypes.c_size_t, ctypes.c_void_p, ctypes.c_size_t]
    lib.ZSTD_decompress.restype = ctypes.c_size_t
    lib.ZSTD_isError.argtypes = [ctypes.c_size_t]
    lib.ZSTD_isError.restype = ctypes.c_uint
    dst = ctypes.create_string_buffer(8192)
    src = ctypes.create_string_buffer(raw, len(raw))
    res = lib.ZSTD_decompress(dst, 8192, src, len(raw))
    if lib.ZSTD_isError(res):
        raise SystemExit('zstd decompression of squashfs id table failed')
    out = dst.raw[:res]
elif comp == 5:
    lib = ctypes.CDLL('liblz4.so.1')
    lib.LZ4_decompress_safe.argtypes = [ctypes.c_void_p, ctypes.c_void_p, ctypes.c_int, ctypes.c_int]
    lib.LZ4_decompress_safe.restype = ctypes.c_int
    dst = ctypes.create_string_buffer(8192)
    src = ctypes.create_string_buffer(raw, len(raw))
    res = lib.LZ4_decompress_safe(src, dst, len(raw), 8192)
    if res < 0:
        raise SystemExit('lz4 decompression of squashfs id table failed')
    out = dst.raw[:res]
else:
    raise SystemExit(f'unsupported squashfs compression id {comp}')
root_id = struct.unpack_from('<I', out, 0)[0]
if root_id != 0:
    raise SystemExit(f'squashfs single uid/gid id is {root_id}, expected 0')
PY
then
  ok "AppImage: squashfs payload is root:root (single id 0)"
else
  fail "AppImage: squashfs ownership check failed"
fi
AI_WORK="$WORK/appimage"
mkdir -p "$AI_WORK"
cp "$APPIMAGE" "$AI_WORK/app"
chmod +x "$AI_WORK/app"
if (cd "$AI_WORK" && ./app --appimage-extract >/dev/null); then
  ok "AppImage: extracted"
  AI_ROOT="$AI_WORK/squashfs-root"
  [ -f "$AI_ROOT/AppRun" ] && [ -x "$AI_ROOT/AppRun" ] && ok "AppImage: AppRun executable" || fail "AppImage: AppRun missing/not executable"
  grep -q '/opt/cromaleta/Cromaleta' "$AI_ROOT/AppRun" || fail "AppImage: AppRun does not launch Cromaleta"
  [ -f "$AI_ROOT/$ICON_NAME" ] || fail "AppImage: top-level icon missing"
  [ -f "$AI_ROOT/$DESKTOP_NAME" ] || fail "AppImage: top-level desktop file missing"
  check_modes "AppImage" "$AI_ROOT" \
    "$AI_ROOT/$DESKTOP_NAME" \
    "$AI_ROOT/usr/share/metainfo/$METAINFO_NAME" no yes
else
  fail "AppImage: extraction failed"
fi

printf '\n== Summary\n'
if [ "$FAILURES" -gt 0 ]; then
  printf 'FAILED: %d failure(s) across %d successful checks\n' "$FAILURES" "$CHECKS" >&2
  exit 1
fi
printf 'PASS: all checks passed (%d checks) for %s linux packages\n' "$CHECKS" "$ARCH"
