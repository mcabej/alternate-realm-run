#!/usr/bin/env bash
# Builds the wardrobe into Assets/RealmRun/Resources, all of it at once. Look at it in Unity: Realm Run/Try on the wardrobe.
#   bash Art/Cast/build.sh                  everything
#   bash Art/Cast/build.sh heads gown       only these. heads: every face, hair, mark, beard and what goes on a head or over an outfit
set -e; cd "$(dirname "$0")/../.."; BLENDER="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.2/blender.exe}"
[ $# = 0 ] && set -- heads coat plate iron ribbed hoodie gown
for what in "$@"; do ("$BLENDER" -b --factory-startup --python Art/Cast/pieces.py -- "$what" 2>&1 | grep -E "^INFO|Error|line " | cut -c1-400) & done; wait
