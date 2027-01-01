#!/bin/bash
# Runs every check that needs no Unity, and fails if any of them does. Needs .NET 8, and Node for parity.
# Tests/check.sh [names]   names: format metas save sound art hall blows bosspace gates parity
# What each one is for stands at the top of its own .cs file in Tests, or of Prototype/parity/check.sh.
# Gates and BossPace only print numbers to read, so they fail only when they do not build or they crash.
cd "$(dirname "$0")/.." || exit 1
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1

names=${*:-format metas save sound art hall blows bosspace gates parity}; names=" ${names,,} "
for name in $names; do case $name in format|metas|save|sound|art|hall|blows|bosspace|gates|parity) ;; *) echo "No check called '$name'. There are: format metas save sound art hall blows bosspace gates parity" >&2; exit 2 ;; esac; done
command -v dotnet > /dev/null || { echo "The checks need .NET 8, and there is no dotnet here." >&2; exit 1; }

logs=$(mktemp -d) || exit 1
trap 'rm -rf "$logs"' EXIT
trap 'trap "" TERM; kill 0; exit 130' INT # background work does not hear Ctrl+C by itself

check() {
  case $1 in
    format) dotnet tool restore && dotnet csharpier check Assets Tests Prototype/parity ;; # to put it right: the same with format
    metas) Tests/metas.sh ;;
    save) cd Tests/Save && dotnet run -c Release ;;
    sound) cd Tests/Sound && dotnet run -c Release ;;
    art) cd Tests/Art && dotnet run -c Release ;;
    hall) cd Tests/Hall && dotnet run -c Release ;;
    blows) cd Tests/Blows && dotnet run -c Release ;;
    bosspace) cd Tests/BossPace && dotnet run -c Release ;;
    gates) cd Tests/Gates && dotnet run -c Release ;;
    parity) Prototype/parity/check.sh ;;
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
lane format metas sound art hall blows bosspace save &
wait

failed=
for name in bosspace gates format metas save sound art hall blows parity; do
  [[ $names == *" $name "* ]] || continue
  [ -e "$logs/$name.passed" ] || failed+=" $name"
  case $name in bosspace|gates) ;; *) [ -e "$logs/$name.passed" ] && continue ;; esac
  printf '\n---------- %s ----------\n' "$name"; cat "$logs/$name"
done
echo
[ -z "$failed" ] || { echo "Failed:$failed"; exit 1; }
echo "All passed"
