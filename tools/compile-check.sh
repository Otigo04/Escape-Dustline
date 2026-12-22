#!/bin/bash
# Compiles the C# of this working copy with Unity's own compiler, without opening the editor and without writing into
# any project. Uses the references of a project that Unity has already compiled:
#   DUSTLINE_LIBRARY  folder of that project (default: the main working copy of this git repository)
# Prints the errors; exit code 0 = all three assemblies compile (game, editor tools, tests). About 20 seconds.
here="$(cd "$(dirname "$0")/.." && pwd)"
main="${DUSTLINE_LIBRARY:-$(dirname "$(git -C "$here" rev-parse --path-format=absolute --git-common-dir)")}"
version="$(sed -n 's/^m_EditorVersion: //p' "$here/ProjectSettings/ProjectVersion.txt" | tr -d '\r')"
# Mac, or Windows in Git Bash (UNITY_EDITORS = folder with the installed versions, default D:/Unity)
sdk="$(ls -d "/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/Resources/Scripting/DotNetSdk" \
  "${UNITY_EDITORS:-D:/Unity}/$version/Editor/Data/DotNetSdk" 2>/dev/null | head -1)"
csc="$(ls "$sdk"/sdk/*/Roslyn/bincore/csc.dll | head -1)"
out="$(mktemp -d)"
# Git Bash does not translate paths inside response files, they need the drive form
if command -v cygpath >/dev/null; then here="$(cygpath -m "$here")"; main="$(cygpath -m "$main")"; out="$(cygpath -m "$out")"; fi
trap 'rm -rf "$out"' EXIT
cd "$main" || exit 2
fail=0
build() { # name, folder(s)
  local name="$1"; shift
  local rsp; rsp="$(ls -t Library/Bee/artifacts/*E.dag/"$name".rsp 2>/dev/null | head -1)"
  [ -n "$rsp" ] || { echo "no $name.rsp in $main/Library, open the project in Unity once"; fail=1; return; }
  # the references and defines of Unity, the sources of this working copy, our own fresh Dustline.dll
  tr -d '\r' < "$rsp" | grep -vE '^"?[^-/].*\.cs"?$|^[-/](out|refout|analyzer|additionalfile|generatedfilesout|doc|pdb)[:=]' |
    grep -vE '^[-/]r(eference)?:.*/Dustline\.(ref\.)?dll"?$' > "$out/$name.rsp"
  [ -f "$out/Dustline.dll" ] && echo "-r:\"$out/Dustline.dll\"" >> "$out/$name.rsp"
  echo "-out:\"$out/$name.dll\"" >> "$out/$name.rsp"
  find "$@" -name '*.cs' | sed 's/.*/"&"/' >> "$out/$name.rsp"
  "$sdk/dotnet" "$csc" -nologo -noconfig "@$out/$name.rsp" > "$out/$name.log" 2>&1 || fail=1
  sed "s#$here/##" "$out/$name.log" | grep -E 'error' | sort -u | head -40
  echo "$name: $(grep -c 'error' "$out/$name.log") errors"
}
a="$here/Assets/_Project"
build Dustline "$a/Scripts"
if [ -f "$out/Dustline.dll" ]; then
  build Assembly-CSharp-Editor "$a/Editor" & one=$!
  build Dustline.Tests.EditMode "$a/Tests/EditMode" & two=$!
  wait $one || fail=1; wait $two || fail=1
fi
[ -f "$out/Assembly-CSharp-Editor.dll" ] && [ -f "$out/Dustline.Tests.EditMode.dll" ] || fail=1
exit $fail
