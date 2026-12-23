#!/usr/bin/env bash
set -eu
godot="${1:?informe o executável do Godot .NET}"
output="${2:?informe a pasta de saída}"
root="$(cd "$(dirname "$0")/.." && pwd)"
build="$root/build/windows"
rm -rf "$build"
mkdir -p "$build" "$output"
"$godot" --headless --path "$root" --export-release Windows "$build/SpaceTrauma.exe"
test -f "$build/SpaceTrauma.exe"
test -f "$build/data_SpaceTrauma_windows_x86_64/SpaceTrauma.dll"
rm -f "$output/atualizacao.zip"
cd "$build"
zip -q9 "$output/atualizacao.zip" SpaceTrauma.pck data_SpaceTrauma_windows_x86_64/SpaceTrauma*
