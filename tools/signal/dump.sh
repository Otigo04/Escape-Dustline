#!/bin/bash
# Checks the layout of Signal Mountain and writes it to a JSON file (for preview.py), without opening the Unity editor.
#   tools/signal/dump.sh <file.json>     DUSTLINE_LIBRARY as in tools/compile-check.sh
set -e
here="$(cd "$(dirname "$0")/../.." && pwd)"
main="${DUSTLINE_LIBRARY:-$(dirname "$(git -C "$here" rev-parse --path-format=absolute --git-common-dir)")}"
file="$(cd "$(dirname "$1")" && pwd)/$(basename "$1")"
version="$(sed -n 's/^m_EditorVersion: //p' "$here/ProjectSettings/ProjectVersion.txt" | tr -d '\r')"
sdk="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/Resources/Scripting/DotNetSdk"
csc="$(ls "$sdk"/sdk/*/Roslyn/bincore/csc.dll | head -1)"
out="$(mktemp -d)"; trap 'rm -rf "$out"' EXIT
cd "$main"
rsp="$(ls -t Library/Bee/artifacts/*E.dag/Dustline.rsp | head -1)"
tr -d '\r' < "$rsp" | grep -vE '^"?[^-/].*\.cs"?$|^[-/](out|refout|analyzer|additionalfile|generatedfilesout|doc|pdb)[:=]' > "$out/base.rsp"
{ cat "$out/base.rsp"; echo "-out:\"$out/Dustline.dll\""; find "$here/Assets/_Project/Scripts" -name '*.cs' | sed 's/.*/"&"/'; } > "$out/game.rsp"
"$sdk/dotnet" "$csc" -nologo -noconfig "@$out/game.rsp" | grep error && exit 1
{ grep -v '^[-/]target' "$out/base.rsp"; echo "-target:exe"; echo "-r:\"$out/Dustline.dll\""; echo "-out:\"$out/dump.dll\""; echo "\"$here/tools/signal/Dump.cs\""; } > "$out/dump.rsp"
"$sdk/dotnet" "$csc" -nologo -noconfig "@$out/dump.rsp" | grep error && exit 1
# where the references lie, reference assemblies replaced by the real ones
{ echo "$out"; sed -nE 's/^[-/]r(eference)?:"?([^"]*)"?$/\2/p' "$rsp" | xargs -n1 dirname | sort -u | sed "s#^\([^/]\)#$main/\1#"; echo "$main/Library/ScriptAssemblies"; } | grep -v '/ref' > "$out/folders.txt"
run="$(ls "$sdk"/shared/Microsoft.NETCore.App | tail -1)"
echo "{\"runtimeOptions\":{\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$run\"}}}" > "$out/dump.runtimeconfig.json"
"$sdk/dotnet" exec "$out/dump.dll" "$file" "$out/folders.txt"
