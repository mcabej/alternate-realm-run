#!/bin/bash
# Holds the C# game against the web prototype, frame by frame. Needs Node and .NET 8. Run this after changing either one.
# ./check.sh [players]   players: hands, keys, clumsy
cd "$(dirname "$0")" || exit 1; [ -d node_modules/three ] || npm i --no-save --silent three@0.149.0; rm -rf out; mkdir out
dotnet build -c Release -v q --nologo Parity.csproj -o bin/parity || exit 1
for p in ${*:-hands keys clumsy}; do for g in 0 1 2 3 4; do for w in 0 1 2; do echo "$g $w $p"; done; done; done > out/wanted
xargs -P "$(nproc)" -L1 bash -c 'f=out/$0-$1-$2.txt; timeout 170 node record.js $0 $1 $2 $f > /dev/null && dotnet bin/parity/Parity.dll $f | head -1 && rm $f' < out/wanted | tee out/results
total=$(wc -l < out/wanted) # a recording that crashed or took too long says nothing, so count what was asked for
good=$(grep -c 'frames match' out/results); echo "$good of $total recordings match"; [ "$total" -gt 0 ] && [ "$good" = "$total" ]
