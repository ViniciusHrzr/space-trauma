#!/usr/bin/env bash
set -u
godot="${1:?informe o executável do Godot .NET}"
root="$(cd "$(dirname "$0")/.." && pwd)"
logs="$(mktemp -d)"
result=0
for name in check check-combat check-dread check-creature check-creature-entries check-manta-entries check-sandbox; do
  echo "== $name"
  timeout 240 "$godot" --headless --path "$root" --fixed-fps 60 -- "--$name" >"$logs/$name.log" 2>&1
  code=$?
  grep -E "FALHA|PROBE|ERROR|Exception" "$logs/$name.log"
  if [ "$code" != 0 ] || ! grep -q "PROBE failures=0" "$logs/$name.log" || grep -q "Exception" "$logs/$name.log"; then
    echo "$name terminou com código $code"
    tail -40 "$logs/$name.log"
    result=1
  fi
done
exit $result
