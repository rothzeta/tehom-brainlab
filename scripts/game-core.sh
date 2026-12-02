#!/usr/bin/env bash
set -euo pipefail
repo_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
action="${1:-help}"
if (( $# )); then shift; fi
mode="${TEHOM_CORE_MODE:-docker}"
sdk_image='mcr.microsoft.com/dotnet/sdk:10.0-alpine@sha256:0294f285d062afacc8b5f6d7febb0cd4ee879320e5585fa15f2f4ebf1feb9ba7'
record_path=''
case "$action" in
  build|test) ;;
  replay)
    if (( $# != 1 )); then echo 'Usage: game-core replay RECORD' >&2; exit 2; fi
    record_path="$(realpath -e -- "$1")"
    if [[ ! -f "$record_path" ]]; then echo 'Replay input must be a file.' >&2; exit 2; fi
    ;;
  play|play-gauntlet) ;;
  *) echo 'Usage: game-core build|test|replay RECORD|play ENCOUNTER PARTY [START]|play-gauntlet PARTY' >&2; exit 2 ;;
esac
if [[ "$mode" == host ]]; then
  if ! command -v dotnet >/dev/null; then echo 'Host mode requires the .NET 10 SDK. Use default Docker mode or install the SDK.' >&2; exit 1; fi
  case "$action" in
    replay) set -- "$record_path" ;;
    play|play-gauntlet) set -- "$repo_root/game-core/content/combat-content.v1.json" "$@" ;;
  esac
  exec sh "$repo_root/game-core/scripts/run.sh" "$action" "$@"
fi
if [[ "$mode" != docker ]]; then echo 'TEHOM_CORE_MODE must be docker or host.' >&2; exit 2; fi
if ! command -v docker >/dev/null; then echo 'Docker is required, or select TEHOM_CORE_MODE=host with the .NET 10 SDK.' >&2; exit 1; fi
mounts=(--mount "type=bind,source=$repo_root,target=/repo")
case "$action" in
  replay) mounts+=(--mount "type=bind,source=$record_path,target=/input/record.json,readonly"); set -- /input/record.json ;;
  play|play-gauntlet) set -- /repo/game-core/content/combat-content.v1.json "$@" ;;
esac
# Keep stdin for scripted play; allocate a terminal only for an interactive caller.
terminal=(-i)
if [[ -t 0 && -t 1 ]]; then terminal+=(-t); fi
exec docker run --rm "${terminal[@]}" --network none --user "$(id -u):$(id -g)" \
  --tmpfs "/tmp/tehom-runtime:mode=0700,uid=$(id -u),gid=$(id -g)" \
  -e XDG_RUNTIME_DIR=/tmp/tehom-runtime \
  -e DOTNET_CLI_HOME=/tmp/tehom-dotnet -e DOTNET_CLI_TELEMETRY_OPTOUT=1 \
  "${mounts[@]}" --workdir /repo "$sdk_image" sh game-core/scripts/run.sh "$action" "$@"
