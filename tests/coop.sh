#!/usr/bin/env bash
set -u
godot="${1:?informe o executável do Godot .NET}"
root="$(cd "$(dirname "$0")/.." && pwd)"
guests="${COOP_GUEST_ROOT:-$root}"
size="${COOP_SIZE:-6}"
export COOP_SIZE="$size"
logs="$(mktemp -d)"
run() {
  timeout 260 "$godot" --headless --path "$(if [ "$1" = anfitriao ]; then echo "$root"; else echo "$guests"; fi)" -- "${@:2}" >"$logs/$1.log" 2>&1
  echo $? >"$logs/$1.code"
}
run anfitriao --check-host &
sleep 3
run lider --check-guest --lead &
for index in $(seq 1 $((size - 2))); do
  run "convidado-$index" --check-guest &
done
extra=""
if [ "$size" = 6 ]; then
  extra="excedente"
  (
    sleep 14
    run excedente --check-full
  ) &
fi
wait
result=0
for name in anfitriao lider $(seq -f "convidado-%g" 1 $((size - 2))) $extra; do
  echo "== $name"
  grep -E "OK  |FALHA|pos=|PROBE|ERROR|Exception" "$logs/$name.log"
  ! grep -q "Exception" "$logs/$name.log" || result=1
  [ "$(cat "$logs/$name.code")" = 0 ] || result=1
done
exit $result
