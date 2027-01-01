#!/bin/bash
# Runs every check that needs no Unity, and fails if any of them does. Needs .NET 8, and Node for parity.
# Tests/check.sh [names]   without names: all of them
# Tests/check.sh --list    their names
# Each project in a folder of Tests is a check by itself, and what it is for stands at the top of its .cs file.
# Gates and BossPace only print numbers to read, so they fail only when they do not build or they crash.
cd "$(dirname "$0")/.." || exit 1
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1

declare -A projects
for project in Tests/*/*.csproj; do
  folder=$(basename "$(dirname "$project")")
  [ "$folder" = Same ] || projects[${folder,,}]=Tests/$folder # Same holds two commits against each other: Tests/same.sh
done
all="format metas $(printf '%s\n' "${!projects[@]}" | sort | tr '\n' ' ')parity"
[ "$1" = --list ] && { echo "$all"; exit; }

names=${*:-$all}; names=" ${names,,} "
for name in $names; do [[ " $all " == *" $name "* ]] || { echo "No check called '$name'. There are: $all" >&2; exit 2; }; done
command -v dotnet > /dev/null || { echo "The checks need .NET 8, and there is no dotnet here." >&2; exit 1; }

logs=$(mktemp -d) || exit 1
trap 'rm -rf "$logs"' EXIT
trap 'trap "" TERM; kill 0; exit 130' INT # background work does not hear Ctrl+C by itself

check() {
  case $1 in
    format) dotnet tool restore && dotnet csharpier check Assets Tests Prototype/parity ;; # to put it right: the same with format
    metas) Tests/metas.sh ;;
    parity) Prototype/parity/check.sh ;;
    *) cd "${projects[$1]}" && dotnet run -c Release ;;
  esac
}

# Runs the wanted ones of these, one after another
lane() {
  local name start result
  for name; do
    [[ $names == *" $name "* ]] || continue
    start=$SECONDS; result=FAIL
    (check "$name") > "$logs/$name" 2>&1 < /dev/null && { result=pass; touch "$logs/$name.passed"; }
    printf '%-8s  %s  %3ds\n' "$name" "$result" $((SECONDS - start))
  done
}

# Parity and Gates each keep about four cores busy or more, so on a small machine they take turns.
# The others take one core between them.
if [ "$(nproc)" -ge 8 ]; then lane parity & lane gates & else lane parity gates & fi
light=" $all "; light=${light/ parity / }; light=${light/ gates / }
lane $light &
wait

failed=
for name in $names; do
  [ -e "$logs/$name.passed" ] || failed+=" $name"
  case $name in bosspace|gates) ;; *) [ -e "$logs/$name.passed" ] && continue ;; esac
  printf '\n---------- %s ----------\n' "$name"; cat "$logs/$name"
done
echo
[ -z "$failed" ] || { echo "Failed:$failed"; exit 1; }
echo "All passed"
