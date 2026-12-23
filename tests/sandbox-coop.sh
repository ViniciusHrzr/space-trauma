#!/usr/bin/env bash
set -u
godot="${1:?informe o executável do Godot .NET}"
root="$(cd "$(dirname "$0")/.." && pwd)"
logs="$(mktemp -d)"
timeout 90 "$godot" --headless --path "$root" -- --check-sandbox-host >"$logs/anfitriao.log" 2>&1 &
host=$!
sleep 3
timeout 90 "$godot" --headless --path "$root" -- --check-sandbox-guest >"$logs/convidado.log" 2>&1 &
guest=$!
result=0
wait "$host" || result=1
wait "$guest" || result=1
for name in anfitriao convidado; do
  echo "== $name"
  grep -E "OK  |FALHA|pos=|PROBE|ERROR|Exception" "$logs/$name.log"
  ! grep -q "Exception" "$logs/$name.log" || result=1
done
exit $result
