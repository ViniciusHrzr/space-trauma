#!/usr/bin/env bash
set -eu
output="${1:?informe a pasta de instalação}"
templates="${2:-}"
version="4.8"
source="https://github.com/godotengine/godot/releases/download/$version-stable"
editor="Godot_v$version-stable_mono_linux_x86_64"
editor_sum="1f1c74707951bb597000bdeaabf5b2ce3df30db558abb5c6a8acd626893bd2cce17b53bca544e1f5ef7431e24670195220e77c236cf4c6eb84e07b0dd337ca6c"
export_file="Godot_v$version-stable_mono_export_templates.tpz"
export_sum="50110c0834c8a5bd183aba85842d6836798084f22f25874d8289f2a4605e2192b732aba35d9298deb46314765f36f8461526fa655f0660fc58495535b130992c"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
download() {
  curl -fsSL --retry 3 "$source/$1" -o "$work/$1"
  echo "$2  $work/$1" | sha512sum -c - >&2
}
mkdir -p "$output"
download "$editor.zip" "$editor_sum"
unzip -qo "$work/$editor.zip" -d "$output"
ln -sf "$editor/Godot_v$version-stable_mono_linux.x86_64" "$output/godot"
if [ "$templates" = --modelos ]; then
  download "$export_file" "$export_sum"
  target="${XDG_DATA_HOME:-$HOME/.local/share}/godot/export_templates/$version.stable.mono"
  mkdir -p "$target"
  unzip -qjo "$work/$export_file" templates/version.txt 'templates/windows_release_x86_64*' -d "$target"
fi
"$output/godot" --version >&2
echo "$output/godot"
