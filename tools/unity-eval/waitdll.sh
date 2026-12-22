# waits until the test assembly is newer than the marker (max 60 s), then a moment for the domain reload
for i in $(seq 60); do
  if [ -n "$(find Library/ScriptAssemblies -name 'Dustline*.dll' -newer "$1/marker")" ]; then sleep 4; echo "compiled after $i s"; exit 0; fi
  sleep 1
done
echo "no new test dll"
