#!/bin/bash
# Is this still the same game? For a change that only tidies up: it plays 28 gates and wanders over every screen in this copy and in an
# older one, and says where the rules, picture, sound, words, music, screens or save first differ. Needs .NET 8. About 30
# seconds with four cores, and a minute with two.
# Tests/same.sh [commit]   commit: what to hold this copy against, origin/master if you leave it out
# TRIALS=off Tests/same.sh  switches off every trial (Trials.cs) in both, to see that without them the game is as it was
cd "$(dirname "$0")/.." || exit 1
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1

commit=$(git rev-parse --verify --quiet "${1:-origin/master}^{commit}") || { echo "There is no commit '${1:-origin/master}'." >&2; exit 2; }
old=$(mktemp -d) || exit 1
trap 'rm -rf "$old"' EXIT
git archive "$commit" Assets/RealmRun/Core Tests/Gates Tests/Same | tar -x -C "$old" || exit 1

# play <folder> <name>
play() { (cd "$1/Tests/Same" && dotnet run -c Release -- write "$old/$2.txt") > "$old/$2.log" 2>&1 || { echo "The $2 copy does not build or play:"; cat "$old/$2.log"; exit 1; }; }
play "$old" old & one=$!
play . new & two=$!
wait $one; a=$?; wait $two; b=$?
[ $a = 0 ] && [ $b = 0 ] || exit 1
tail -n 1 "$old/new.log"
dotnet Tests/Same/bin/Release/net8.0/Same.dll hold "$old/old.txt" "$old/new.txt"
