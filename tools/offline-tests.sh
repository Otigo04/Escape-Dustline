#!/bin/bash
# Runs test classes that need no scene and no engine calls (plans, maths, layouts), without opening the Unity editor.
#   tools/offline-tests.sh <Class> [<Class>...]     DUSTLINE_LIBRARY as in tools/compile-check.sh
# A test that calls into the engine is reported as ENGINE, not as failed: run it in the editor.
set -e
here="$(cd "$(dirname "$0")/.." && pwd)"
main="${DUSTLINE_LIBRARY:-$(dirname "$(git -C "$here" rev-parse --path-format=absolute --git-common-dir)")}"
version="$(sed -n 's/^m_EditorVersion: //p' "$here/ProjectSettings/ProjectVersion.txt" | tr -d '\r')"
sdk="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/Resources/Scripting/DotNetSdk"
csc="$(ls "$sdk"/sdk/*/Roslyn/bincore/csc.dll | head -1)"
out="$(mktemp -d)"; trap 'rm -rf "$out"' EXIT
cd "$main"
build() { # name, folder
  rsp="$(ls -t Library/Bee/artifacts/*E.dag/"$1".rsp | head -1)"
  tr -d '\r' < "$rsp" | grep -vE '^"?[^-/].*\.cs"?$|^[-/](out|refout|analyzer|additionalfile|generatedfilesout|doc|pdb)[:=]' |
    grep -vE '^[-/]r(eference)?:.*/Dustline\.(ref\.)?dll"?$' > "$out/$1.base"
  { cat "$out/$1.base"; [ -f "$out/Dustline.dll" ] && echo "-r:\"$out/Dustline.dll\""; echo "-out:\"$out/$1.dll\""; find "$here/Assets/_Project/$2" -name '*.cs' | sed 's/.*/"&"/'; } > "$out/$1.rsp"
  ! "$sdk/dotnet" "$csc" -nologo -noconfig "@$out/$1.rsp" | grep error || exit 1
}
build Dustline Scripts
build Dustline.Tests.EditMode Tests/EditMode
cat > "$out/Run.cs" <<'C'
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

static class Run
{
    static int Main(string[] args)
    {
        string[] folders = File.ReadAllLines(args[0]);
        AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
        {
            string file = folders.Select(f => Path.Combine(f, new AssemblyName(e.Name).Name + ".dll")).FirstOrDefault(File.Exists);
            return file != null ? Assembly.LoadFrom(file) : null;
        };
        Assembly tests = Assembly.LoadFrom(args[1]);
        int ok = 0, bad = 0, engine = 0;
        foreach (string name in args.Skip(2))
        {
            Type type = tests.GetTypes().First(t => t.Name == name);
            foreach (MethodInfo m in type.GetMethods().Where(m => m.GetCustomAttributes().Any(a => a.GetType().Name.StartsWith("Test"))))
                foreach (object[] values in Cases(m))
                {
                    string label = name + "." + m.Name + (values.Length > 0 ? "(" + string.Join(", ", values) + ")" : "");
                    try { m.Invoke(Activator.CreateInstance(type), values); ok++; }
                    catch (TargetInvocationException e)
                    {
                        Exception why = e.InnerException;
                        while (why is TypeInitializationException && why.InnerException != null) why = why.InnerException;
                        bool native = why is System.Security.SecurityException || why is MissingMethodException || why is EntryPointNotFoundException;
                        if (native) engine++; else bad++;
                        Console.WriteLine((native ? "ENGINE " : "FAIL ") + label + ": " + why.GetType().Name + " " + why.Message.Trim());
                    }
                }
        }
        Console.WriteLine($"passed {ok}, failed {bad}, need the editor {engine}");
        return bad == 0 ? 0 : 1;
    }

    static IEnumerable<object[]> Cases(MethodInfo m)
    {
        var made = m.GetCustomAttributes().Where(a => a.GetType().Name == "TestCaseAttribute").Select(a => (object[])a.GetType().GetProperty("Arguments").GetValue(a)).ToList();
        if (made.Count > 0)
            return made;
        Attribute source = m.GetCustomAttributes().FirstOrDefault(a => a.GetType().Name == "TestCaseSourceAttribute");
        if (source != null)
        {
            var from = (string)source.GetType().GetProperty("SourceName").GetValue(source);
            const BindingFlags Any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            object list = m.DeclaringType.GetMethod(from, Any)?.Invoke(null, null) ?? m.DeclaringType.GetField(from, Any)?.GetValue(null) ?? m.DeclaringType.GetProperty(from, Any).GetValue(null);
            return ((IEnumerable)list).Cast<object>().Select(v => v as object[] ?? new[] { v }).ToArray();
        }
        IEnumerable<object[]> all = new[] { new object[0] };
        foreach (ParameterInfo p in m.GetParameters())
        {
            Attribute values = p.GetCustomAttributes().FirstOrDefault(a => a.GetType().GetMethod("GetData") != null);
            if (values == null)
                throw new Exception($"{m.DeclaringType.Name}.{m.Name}: parameter {p.Name} has no values this runner knows");
            var list = ((IEnumerable)values.GetType().GetMethods().First(x => x.Name == "GetData").Invoke(values, new object[] { Wrapper(m, p) })).Cast<object>().ToArray();
            all = all.SelectMany(head => list.Select(v => head.Append(v).ToArray())).ToArray();
        }
        return all;
    }

    static object Wrapper(MethodInfo m, ParameterInfo p)
    {
        Assembly nunit = p.GetCustomAttributes().First(a => a.GetType().GetMethod("GetData") != null).GetType().Assembly;
        object method = Activator.CreateInstance(nunit.GetType("NUnit.Framework.Internal.MethodWrapper"), m.DeclaringType, m);
        return Activator.CreateInstance(nunit.GetType("NUnit.Framework.Internal.ParameterWrapper"), method, p);
    }
}
C
{ grep -v '^[-/]target' "$out/Dustline.base"; echo "-target:exe"; echo "-out:\"$out/run.dll\""; echo "\"$out/Run.cs\""; } > "$out/run.rsp"
! "$sdk/dotnet" "$csc" -nologo -noconfig "@$out/run.rsp" | grep error || exit 1
{ echo "$out"; cat "$out"/*.base | sed -nE 's/^[-/]r(eference)?:"?([^"]*)"?$/\2/p' | tr '\n' '\0' | xargs -0 -n1 dirname | sort -u | sed "s#^\([^/]\)#$main/\1#"; echo "$main/Library/ScriptAssemblies"; } | grep -v '/ref' > "$out/folders.txt"
run="$(ls "$sdk"/shared/Microsoft.NETCore.App | tail -1)"
echo "{\"runtimeOptions\":{\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$run\"}}}" > "$out/run.runtimeconfig.json"
# the tests look for files of their own checkout, which may be another branch than the one with the Library
cd "$here"
"$sdk/dotnet" exec "$out/run.dll" "$out/folders.txt" "$out/Dustline.Tests.EditMode.dll" "$@"
