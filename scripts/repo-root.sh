#!/bin/sh
set -eu

if [ "$#" -ne 0 ]; then
  printf 'Usage: repo-root\n' >&2
  exit 2
fi

CDPATH= cd -- "$(dirname -- "$0")/.."
pwd -P
