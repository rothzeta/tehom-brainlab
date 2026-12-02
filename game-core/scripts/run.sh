#!/usr/bin/env sh
set -eu
core_root="$(cd -- "$(dirname -- "$0")/.." && pwd)"
action="${1:-help}"
if [ "$#" -gt 0 ]; then shift; fi
case "$action" in
  build) exec dotnet build "$core_root/Tehom.GameCore.sln" --nologo "$@" ;;
  test) exec dotnet run --project "$core_root/tests/Tehom.GameCore.Tests" -- "$@" ;;
  replay|fight|gauntlet|play|play-gauntlet|apply|preview|legal)
    exec dotnet run --project "$core_root/src/Tehom.GameCore.Cli" -- "$action" "$@" ;;
  *) echo 'Usage: sh game-core/scripts/run.sh build|test|replay|fight|gauntlet|play|play-gauntlet|apply|preview|legal [args...]' >&2; exit 2 ;;
esac
