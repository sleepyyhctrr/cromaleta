#!/usr/bin/env bash
# Package Cromaleta for macOS (Cromaleta.app in a permission-preserving .zip,
# ad hoc codesign and .dmg when running on macOS).
# Usage: bash beyond/Packaging/build-macos.sh <arm64|x64>
set -euo pipefail

SCRIPT_DIR=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
ROOT=$(CDPATH= cd -- "$SCRIPT_DIR/../.." && pwd)
# shellcheck source=common.sh
. "$SCRIPT_DIR/common.sh"

usage() {
  printf 'usage: %s <arm64|x64>\n' "$0" >&2
  exit 2
}

[ "$#" -eq 1 ] || usage
ARCH="$1"
case "$ARCH" in
  arm64|x64) ;;
  *) usage ;;
esac

OS=$(uname -s)
case "$OS" in
  Darwin|Linux) ;;
  *) die "build-macos.sh must run on macOS or Linux" ;;
esac

check_cmd dotnet python3 tar zip
command -v sha256sum >/dev/null 2>&1 || command -v shasum >/dev/null 2>&1 || die "sha256sum or shasum is required"

export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=true

VERSION=$(read_version "$ROOT")
RID="osx-$ARCH"
OUT="${OUT_DIR:-$ROOT/artifacts/beyond}"
mkdir -p "$OUT"

WORK=$(mktemp -d "${TMPDIR:-/tmp}/cromaleta-macos-${ARCH}.XXXXXX")
cleanup() {
  restore_locks "$WORK/lockbackup"
  rm -rf "$WORK"
}
trap cleanup EXIT

backup_locks "$WORK/lockbackup"

APP="$WORK/Cromaleta.app"
MACOS_DIR="$APP/Contents/MacOS"
RES_DIR="$APP/Contents/Resources"
mkdir -p "$MACOS_DIR" "$RES_DIR/licenses"

publish_rid "beyond/App/App.csproj" "$RID" "$MACOS_DIR"
[ -f "$MACOS_DIR/Cromaleta" ] || die "Published App executable 'Cromaleta' is missing"
[ -f "$MACOS_DIR/Cromaleta.dll" ] || die "Published Cromaleta.dll is missing"

if [ -f "$ROOT/beyond/Cli/Cli.csproj" ]; then
  publish_rid "beyond/Cli/Cli.csproj" "$RID" "$MACOS_DIR"
  [ -f "$MACOS_DIR/cromactl" ] || die "Published CLI executable 'cromactl' is missing"
else
  warn "beyond/Cli/Cli.csproj not found; omitting cromactl from Cromaleta.app"
fi

normalize_publish "$MACOS_DIR"

cp "$ROOT/LICENSE" "$RES_DIR/LICENSE"
cp "$ROOT/THIRD_PARTY.md" "$RES_DIR/THIRD_PARTY.md"
copy_runtime_licenses "$MACOS_DIR" "$RID" "$RES_DIR/licenses"
python3 "$SCRIPT_DIR/make-icns.py" "$ROOT/src/Studio.App/Brand.ico" "$RES_DIR/Cromaleta.icns"
chmod 644 "$RES_DIR/Cromaleta.icns" "$RES_DIR/LICENSE" "$RES_DIR/THIRD_PARTY.md"

cat > "$APP/Contents/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleDevelopmentRegion</key>
  <string>en</string>
  <key>CFBundleDisplayName</key>
  <string>Cromaleta</string>
  <key>CFBundleExecutable</key>
  <string>Cromaleta</string>
  <key>CFBundleIconFile</key>
  <string>Cromaleta.icns</string>
  <key>CFBundleIdentifier</key>
  <string>io.github.sleepyyhctrr.cromaleta</string>
  <key>CFBundleInfoDictionaryVersion</key>
  <string>6.0</string>
  <key>CFBundleName</key>
  <string>Cromaleta</string>
  <key>CFBundlePackageType</key>
  <string>APPL</string>
  <key>CFBundleShortVersionString</key>
  <string>$VERSION</string>
  <key>CFBundleVersion</key>
  <string>$VERSION</string>
  <key>LSApplicationCategoryType</key>
  <string>public.app-category.graphics-design</string>
  <key>LSMinimumSystemVersion</key>
  <string>14.0</string>
  <key>NSHighResolutionCapable</key>
  <true/>
  <key>CFBundleDocumentTypes</key>
  <array>
    <dict>
      <key>CFBundleTypeName</key>
      <string>Folder</string>
      <key>CFBundleTypeRole</key>
      <string>Viewer</string>
      <key>LSHandlerRank</key>
      <string>Alternate</string>
      <key>LSItemContentTypes</key>
      <array>
        <string>public.folder</string>
      </array>
    </dict>
  </array>
</dict>
</plist>
EOF
chmod 644 "$APP/Contents/Info.plist"
find "$APP" -type d -exec chmod 755 {} +
find "$RES_DIR" -type f -exec chmod 644 {} +

if [ "$OS" = Darwin ]; then
  info "Signing Cromaleta.app ad hoc with codesign (no Developer ID, no notarization)"
  while IFS= read -r -d '' file; do
    if file "$file" | grep -q 'Mach-O'; then
      codesign --force --sign - --timestamp=none "$file"
    fi
  done < <(find "$MACOS_DIR" -type f -print0)
  codesign --force --sign - --timestamp=none "$APP"
  codesign --verify --deep --strict --verbose=2 "$APP"
else
  # rcodesign seals the bundle ad hoc from Linux. Apple Silicon refuses programs without any signature.
  RCS="${XDG_CACHE_HOME:-$HOME/.cache}/cromaleta-packaging/rcodesign-0.29.0"
  if [ "$(uname -m)" = x86_64 ]; then
    fetch_verified "https://github.com/indygreg/apple-platform-rs/releases/download/apple-codesign/0.29.0/apple-codesign-0.29.0-x86_64-unknown-linux-musl.tar.gz" \
      "$RCS.tar.gz" dbe85cedd8ee4217b64e9a0e4c2aef92ab8bcaaa41f20bde99781ff02e600002
    mkdir -p "$RCS"
    tar -xzf "$RCS.tar.gz" -C "$RCS" --strip-components=1
    info "Signing Cromaleta.app ad hoc with rcodesign (no Developer ID, no notarization)"
    "$RCS/rcodesign" sign "$APP"
    "$RCS/rcodesign" print-signature-info "$APP" > "$WORK/signature.txt"
    grep -q 'code_directory' "$WORK/signature.txt" || die "The bundle has no signature"
    [ -f "$APP/Contents/_CodeSignature/CodeResources" ] || die "The bundle is not sealed"
  else
    warn "No rcodesign for this machine: the bundle is not sealed"
  fi
  warn "Not running on macOS: no .dmg"
fi

ZIP="$OUT/Cromaleta-$VERSION-macos-$ARCH.zip"
info "Creating $ZIP"
rm -f "$ZIP"
(
  cd "$WORK"
  zip -9 -r -X "$ZIP" Cromaleta.app >/dev/null
)
chmod 644 "$ZIP"

if [ "$OS" = Darwin ]; then
  DMG="$OUT/Cromaleta-$VERSION-macos-$ARCH.dmg"
  DMG_ROOT="$WORK/dmg"
  mkdir -p "$DMG_ROOT"
  cp -a "$APP" "$DMG_ROOT/Cromaleta.app"
  ln -s /Applications "$DMG_ROOT/Applications"
  info "Creating $DMG"
  rm -f "$DMG"
  hdiutil create -quiet -volname "Cromaleta $VERSION" -srcfolder "$DMG_ROOT" -ov -format UDZO "$DMG"
  chmod 644 "$DMG"
fi

write_checksums "$OUT"
info "macOS $ARCH packages:"
cat "$OUT/SHA256SUMS.txt"
