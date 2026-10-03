#!/bin/sh
set -eu

if [ "$#" -ne 0 ]; then
  printf 'usage: repo-root (takes no arguments)\n' >&2
  exit 2
fi

CDPATH= cd -- "$(dirname -- "$0")/.." && pwd
