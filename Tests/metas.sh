#!/bin/bash
# Every file and folder Unity imports has its .meta in git, and no .meta is left behind. Without one, every copy of the project makes up its own.
cd "$(dirname "$0")/.." || exit 1
files=$(git ls-files --cached --others --exclude-standard Assets | sort -u | while read -r f; do [ -e "$f" ] && echo "$f"; done)
plain=$(grep -v '\.meta$' <<< "$files")
folders=$(sed 's#/[^/]*$##' <<< "$plain" | awk -F/ '{p=$1; for(i=2;i<=NF;i++){p=p"/"$i; print p}}' | sort -u)
wanted=$(printf '%s\n%s\n' "$plain" "$folders" | grep -vE '(^|/)\.|~(/|$)' | sed 's/$/.meta/' | sort -u)
there=$(grep '\.meta$' <<< "$files" | sort -u)
missing=$(comm -23 <(echo "$wanted") <(echo "$there") | sed 's/^/no such file: /')
left=$(comm -13 <(echo "$wanted") <(echo "$there") | sed 's/^/belongs to nothing: /')
[ -z "$missing$left" ] || { printf '%s\n' "$missing" "$left" | grep .; exit 1; }
