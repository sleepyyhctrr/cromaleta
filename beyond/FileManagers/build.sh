#!/bin/sh
# Builds the four libraries. usage: build.sh <output folder>   (needs the -dev packages listed in the README)
set -eu
here=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd); out=$1; mkdir -p "$out"
make_one() { # manager, pkg-config name
  cc -std=gnu11 -O2 -fPIC -shared -Wall -Wextra -Werror -fvisibility=hidden -Wl,-z,relro,-z,now -D_FORTIFY_SOURCE=2 -DFOR_$1 \
    $(pkg-config --cflags "$2" | sed 's/-I/-isystem /g') "$here/cromaleta-extension.c" -o "$out/$3" $(pkg-config --libs "$2")
  strip --strip-unneeded "$out/$3"
}
make_one NAUTILUS libnautilus-extension-4 nautilus-cromaleta.so
make_one NEMO libnemo-extension nemo-cromaleta.so
make_one CAJA libcaja-extension caja-cromaleta.so
make_one THUNAR thunarx-3 thunar-cromaleta.so
