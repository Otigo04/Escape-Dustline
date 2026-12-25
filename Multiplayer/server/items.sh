#!/usr/bin/env bash
# Writes src/items.ts, every item a letter may carry, from the item files of the current commit. Run it after items were added.
set -euo pipefail
cd "$(dirname "$0")"
{
    echo "// Written by items.sh, do not edit. Item id -> name."
    echo "const ITEMS: { [id: string]: string } = {"
    git grep -hE '^  (id|displayName):' "${1:-HEAD}" -- ':/Assets/_Project/ScriptableObjects/Items/*.asset' | tr -d '\r' | awk '
        /^  id: /{id=$2; next}
        /^  displayName: /{sub(/^  displayName: /,""); if ($0 ~ /^\x27.*\x27$/) {$0=substr($0,2,length($0)-2); gsub(/\x27\x27/,"\x27")} if ($0 !~ /^"/) {gsub(/\\/,"\\\\"); gsub(/"/,"\\\""); $0="\"" $0 "\""} if (id!="") print "    \"" id "\": " $0 ","; id=""}' | sort
    echo "};"
} > src/items.ts
grep -c '": "' src/items.ts
