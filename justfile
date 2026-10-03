set positional-arguments

# List repository commands.
default:
    @just --list

# Inspect development tools and Docker daemon access.
doctor:
    @./bin/doctor

# Print this checkout's absolute repository root.
repo-root *args:
    @./bin/repo-root "$@"

# Export registered SVG tokens as PNGs (requires Python and CairoSVG).
export-tokens *args:
    @./bin/export-token-pngs "$@"
