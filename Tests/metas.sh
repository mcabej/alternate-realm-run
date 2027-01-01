#!/bin/bash
# Every file and folder Unity imports has its .meta in git with an id of its own, and no .meta is left behind. Without one, every copy of the project makes up its own.
# Art and sound also say how they are read: from a .meta that does not, Unity takes the settings of its very first versions.
cd "$(dirname "$0")/.." || exit 1
files=$(git ls-files --cached --others --exclude-standard Assets | sort -u | while IFS= read -r f; do [ -e "$f" ] && echo "$f"; done)
plain=$(grep -v '\.meta$' <<< "$files")
folders=$(sed 's#/[^/]*$##' <<< "$plain" | awk -F/ '{p=$1; for(i=2;i<=NF;i++){p=p"/"$i; print p}}' | sort -u)
wanted=$(printf '%s\n%s\n' "$plain" "$folders" | grep -vE '(^|/)\.|~(/|$)' | sed 's/$/.meta/' | sort -u)
there=$(grep '\.meta$' <<< "$files" | sort -u)
missing=$(comm -23 <(echo "$wanted") <(echo "$there") | sed 's/^/no such file: /')
left=$(comm -13 <(echo "$wanted") <(echo "$there") | sed 's/^/belongs to nothing: /')
ids=$(tr '\n' '\0' <<< "$there" | xargs -0 grep -HE '^guid: [0-9a-f]{32}[[:space:]]*$' | tr -d '\r' | sed -E 's/(.*):guid: (.*)/\2 \1/' | sort)
none=$(comm -23 <(echo "$there") <(cut -d' ' -f2- <<< "$ids" | sort -u) | sed 's/^/has no proper guid: /')
twice=$(awk '$1 && $1 == last { print "has the guid of another file: " substr($0, 34) } { last = $1 }' <<< "$ids")
mute=$(grep -E '\.(png|fbx|ogg|wav|mp3)\.meta$' <<< "$there" | tr '\n' '\0' | xargs -0 grep -L 'Importer:' | sed 's/^/does not say how it is read, so let Unity write it or copy a neighbour: /')
[ -z "$missing$left$none$twice$mute" ] || { printf '%s\n' "$missing" "$left" "$none" "$twice" "$mute" | grep .; exit 1; }
