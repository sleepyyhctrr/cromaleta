# shellcheck shell=bash
# Shared helpers for beyond/Packaging scripts. Requires bash (3.2+ on macOS).

die() {
  printf 'error: %s\n' "$*" >&2
  exit 1
}

warn() {
  printf 'warning: %s\n' "$*" >&2
}

info() {
  printf '%s\n' "$*" >&2
}

sha256_of() {
  if command -v sha256sum >/dev/null 2>&1; then
    sha256sum "$1" | awk '{print $1}'
  else
    shasum -a 256 "$1" | awk '{print $1}'
  fi
}

read_version() {
  local root="$1" ver
  ver=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$root/Directory.Build.props" | head -n 1 | tr -d '[:space:]')
  [ -n "$ver" ] || die "Could not read <Version> from $root/Directory.Build.props"
  printf '%s\n' "$ver"
}

source_date_epoch() {
  local root="$1" epoch
  if [ -n "${SOURCE_DATE_EPOCH:-}" ]; then
    printf '%s\n' "$SOURCE_DATE_EPOCH"
    return 0
  fi
  epoch=$(git -C "$root" log -1 --format=%ct 2>/dev/null || true)
  if [ -z "$epoch" ]; then
    epoch=$(date +%s)
  fi
  printf '%s\n' "$epoch"
}

check_cmd() {
  local cmd
  for cmd in "$@"; do
    command -v "$cmd" >/dev/null 2>&1 || die "Required command not found: $cmd"
  done
}

fetch_verified() {
  local url="$1" dest="$2" want="$3" got tmp
  if [ -f "$dest" ]; then
    got=$(sha256_of "$dest")
    if [ "$got" = "$want" ]; then
      return 0
    fi
    warn "Cached $dest does not match the pinned SHA-256; downloading it again"
    rm -f "$dest"
  fi
  mkdir -p "$(dirname "$dest")"
  tmp="$dest.part.$$"
  info "Downloading $url"
  if ! curl -fsSL --retry 3 --connect-timeout 20 -o "$tmp" "$url"; then
    rm -f "$tmp"
    die "Download failed: $url"
  fi
  got=$(sha256_of "$tmp")
  if [ "$got" != "$want" ]; then
    rm -f "$tmp"
    die "SHA-256 mismatch for $url (got $got, expected $want)"
  fi
  mv "$tmp" "$dest"
}

# The repository ships plain packages.lock.json files without RID sections.
# Cross-RID restore therefore rewrites them; back them up and restore them on exit.
backup_locks() {
  local backup="$1" list="$1.list" f
  mkdir -p "$backup"
  (
    cd "$ROOT"
    find . -name packages.lock.json -not -path '*/obj/*' -not -path './artifacts/*' -not -path './.git/*' | LC_ALL=C sort
  ) > "$list"
  while IFS= read -r f; do
    mkdir -p "$backup/$(dirname "$f")"
    cp -p "$ROOT/$f" "$backup/$f"
  done < "$list"
}

restore_locks() {
  local backup="$1" list="$1.list" f
  [ -f "$list" ] || return 0
  if [ -n "${ROOT:-}" ]; then
    while IFS= read -r f; do
      if [ -f "$backup/$f" ]; then
        cp -p "$backup/$f" "$ROOT/$f"
      fi
    done < "$list"
  fi
}

publish_rid() {
  local project="$1" rid="$2" out="$3"
  info "Publishing $project for $rid (self-contained, ReadyToRun, no trimming)..."
  dotnet restore "$ROOT/$project" -r "$rid" \
    -p:SelfContained=true -p:PublishReadyToRun=true --force-evaluate
  dotnet publish "$ROOT/$project" -c Release -r "$rid" \
    --self-contained true --no-restore \
    -p:PublishReadyToRun=true -p:PublishTrimmed=false \
    -p:DebugType=none -p:DebugSymbols=false \
    -o "$out"
}

normalize_publish() {
  local dir="$1" name
  find "$dir" -type f -name '*.pdb' -delete
  if find "$dir" -type f -name '*.pdb' | grep -q .; then
    die "PDB files remain in $dir"
  fi
  find "$dir" -type d -exec chmod 755 {} +
  find "$dir" -type f -exec chmod 644 {} +
  while IFS= read -r -d '' name; do
    chmod 755 "$name"
  done < <(find "$dir" -type f \( -name '*.so' -o -name '*.so.*' -o -name '*.dylib' \
    -o -name 'Cromaleta' -o -name 'cromactl' -o -name 'createdump' \) -print0)
}

copy_runtime_licenses() {
  local publish_dir="$1" rid="$2" dest="$3"
  local ver src pkg_root
  ver=$(python3 - "$publish_dir/Cromaleta.runtimeconfig.json" <<'PY'
import json, sys
with open(sys.argv[1], encoding='utf-8') as fh:
    data = json.load(fh)
opts = data.get('runtimeOptions', {})
versions = []
for key in ('includedFrameworks', 'frameworks'):
    for fw in opts.get(key) or []:
        if fw.get('name') == 'Microsoft.NETCore.App' and fw.get('version'):
            versions.append(fw['version'])
fw = opts.get('framework') or {}
if fw.get('name') == 'Microsoft.NETCore.App' and fw.get('version'):
    versions.append(fw['version'])
print(versions[0] if versions else '')
PY
)
  [ -n "$ver" ] || die "Could not determine Microsoft.NETCore.App version from $publish_dir/Cromaleta.runtimeconfig.json"
  pkg_root="${NUGET_PACKAGES:-$HOME/.nuget/packages}"
  src="$pkg_root/microsoft.netcore.app.runtime.$rid/$ver"
  [ -d "$src" ] || die "Runtime pack not found: $src"
  mkdir -p "$dest"
  local lic="" notice=""
  for f in "$src/LICENSE.TXT" "$src/license.txt" "$src/LICENSE.txt"; do
    if [ -f "$f" ]; then lic="$f"; break; fi
  done
  for f in "$src/THIRD-PARTY-NOTICES.TXT" "$src/third-party-notices.txt" "$src/THIRD-PARTY-NOTICES.txt"; do
    if [ -f "$f" ]; then notice="$f"; break; fi
  done
  [ -n "$lic" ] || die "Missing .NET runtime license in $src"
  [ -n "$notice" ] || die "Missing .NET runtime third-party notices in $src"
  cp "$lic" "$dest/Microsoft.NETCore.App-LICENSE.TXT"
  cp "$notice" "$dest/Microsoft.NETCore.App-THIRD-PARTY-NOTICES.TXT"
  chmod 644 "$dest/Microsoft.NETCore.App-LICENSE.TXT" "$dest/Microsoft.NETCore.App-THIRD-PARTY-NOTICES.TXT"
}

extract_hicolor() {
  local ico="$1" stage_icons_parent="$2" work_icons="$3" size
  mkdir -p "$work_icons"
  python3 "$SCRIPT_DIR/extract-icons.py" "$ico" "$work_icons"
  for size in 16 24 32 48 64 96 128 256; do
    [ -f "$work_icons/$size.png" ] || die "Brand.ico has no ${size}x${size} PNG frame"
    mkdir -p "$stage_icons_parent/usr/share/icons/hicolor/${size}x${size}/apps"
    cp "$work_icons/$size.png" "$stage_icons_parent/usr/share/icons/hicolor/${size}x${size}/apps/io.github.sleepyyhctrr.cromaleta.png"
    chmod 644 "$stage_icons_parent/usr/share/icons/hicolor/${size}x${size}/apps/io.github.sleepyyhctrr.cromaleta.png"
  done
}

write_checksums() {
  local out="$1" f sum tmp
  tmp="$out/SHA256SUMS.txt.tmp"
  : > "$tmp"
  (
    cd "$out"
    export LC_ALL=C
    for f in Cromaleta-*; do
      [ -f "$f" ] || continue
      sum=$(sha256_of "$f")
      printf '%s  %s\n' "$sum" "$f"
    done
  ) >> "$tmp"
  [ -s "$tmp" ] || { rm -f "$tmp"; die "No Cromaleta-* artifacts found in $out"; }
  mv "$tmp" "$out/SHA256SUMS.txt"
}
