#!/bin/sh
set -eu

if [ "$#" -ne 0 ]; then
  printf 'usage: repo-root\n' >&2
  exit 1
fi

repo_root=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
printf '%s\n' "$repo_root"
