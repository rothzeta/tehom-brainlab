set positional-arguments

# List repository commands.
default:
    @just --list

# Print the absolute path of this checkout's root.
repo-root *args:
    @./bin/repo-root "$@"

# Inspect development tools and Docker daemon access.
doctor:
    @./bin/doctor

# Export registered SVG tokens as PNGs (requires Python and CairoSVG).
export-tokens *args:
    @./bin/export-token-pngs "$@"

# Resolve or launch a portable role with an explicit model route.
agent-routing *args:
    @./bin/agent-routing "$@"

# Test routing and launch boundaries with stub executables.
test-agent-routing *args:
    @./bin/test-agent-routing "$@"

# POC 001: install.
poc-001-install *args:
    @./poc-001-linked-formation/bin/run install "$@"

# POC 001: dev.
poc-001-dev *args:
    @./poc-001-linked-formation/bin/run dev "$@"

# POC 001: typecheck.
poc-001-typecheck *args:
    @./poc-001-linked-formation/bin/run typecheck "$@"

# POC 001: test.
poc-001-test *args:
    @./poc-001-linked-formation/bin/run test "$@"

# POC 001: build.
poc-001-build *args:
    @./poc-001-linked-formation/bin/run build "$@"

# POC 001: preview.
poc-001-preview *args:
    @./poc-001-linked-formation/bin/run preview "$@"
