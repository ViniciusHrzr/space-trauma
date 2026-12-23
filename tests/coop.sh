#!/usr/bin/env bash
set -u
godot="${1:?informe o executável do Godot .NET}"
root="$(cd "$(dirname "$0")/.." && pwd)"
logs="$(mktemp -d)"
run() {
  timeout 150 "$godot" --headless --path "$root" -- "${@:2}" >"$logs/$1.log" 2>&1
  echo $? >"$logs/$1.code"
}
run anfitriao --check-host &
sleep 3
run lider --check-guest --lead &
run convidado-1 --check-guest &
run convidado-2 --check-guest &
wait
result=0
for name in anfitriao lider convidado-1 convidado-2; do
  echo "== $name"
  grep -E "OK  |FALHA|pos=|PROBE|ERROR|Exception" "$logs/$name.log"
  [ "$(cat "$logs/$name.code")" = 0 ] || result=1
done
exit $result
