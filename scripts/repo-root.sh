#!/bin/sh
set -eu

if [ "$#" -ne 0 ]; then
  printf 'Usage: repo-root\n' >&2
  exit 1
fi

# Resolve this checkout from the script location, independently of Git and cwd.
repo_root=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd -P)
printf '%s\n' "$repo_root"
