#!/usr/bin/env bash
# Builds the line-up into Assets/RealmRun/Resources, all of them at once, and a picture of them side by side to look at.
#   bash Art/Cast/build.sh                  everybody
#   bash Art/Cast/build.sh ivory night      only these
set -e; cd "$(dirname "$0")/../.."; BLENDER="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.2/blender.exe}"; HERE=Art/Cast; OUT="${OUT:-$(cygpath -m "${TMPDIR:-/tmp}" 2>/dev/null || echo /tmp)/realm-cast}"; mkdir -p "$OUT/out"
[ $# = 0 ] && set -- ivory knight giant frost ember night
for who in "$@"; do ("$BLENDER" -b --factory-startup --python $HERE/cast.py -- "$OUT/out" "$who" 2>&1 | grep -E "^INFO .* faces|Error|line " | cut -c1-400) & done; wait
"$BLENDER" -b --factory-startup --python $HERE/stack.py -- line-up "$@" "$OUT" | grep Error || echo "Look at $OUT/out/line-up.png"
