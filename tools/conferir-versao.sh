#!/usr/bin/env bash
set -eu
root="$(cd "$(dirname "$0")/.." && pwd)"
version="$(sed -n 's/^config\/version="\(.*\)"$/\1/p' "$root/project.godot")"
tag="${1:-v$version}"
if ! [[ "$tag" =~ ^v[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
  echo "A marca $tag precisa ter o formato v1.2.3" >&2
  exit 1
fi
if [ "$tag" != "v$version" ]; then
  echo "A marca é $tag, mas project.godot diz $version" >&2
  exit 1
fi
if ! git -C "$root" merge-base --is-ancestor HEAD origin/main; then
  echo "A marca $tag aponta para um commit fora da main" >&2
  exit 1
fi
echo "$tag"
