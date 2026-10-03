# Repo-root command — Implementer

- Task: `orch-claude-repo-root`; author/role: Claude, Implementer (worker `oc-claude-impl`).
- Date: 2026-10-03.
- Status: `complete`.
- Base: `ccd0668c25af53d72a55c2148311b122d64ae036` on `experiment/orch-claude-delivery`. Candidate branch: `orch-claude-repo-root/candidate`. Implementation commit: `d10b6cdfd992ba1223ed3a3365fbacd0a1218065`; this report, the task log, and doc updates are in the following commit on the same branch. Not merged or pushed.

## Outcome

`just repo-root` and `bin/repo-root` print exactly one line, the physical absolute path of the checkout containing the script, and exit 0. The path is resolved from the script's own location, so the caller's working directory and Git state do not matter. Any argument produces `usage: repo-root (takes no arguments)` on stderr, empty stdout, and exit 2. The recipe is `repo-root *args: @./bin/repo-root "$@"`; the entry point mirrors the existing `bin/doctor` pattern. Only POSIX `sh`, Python stdlib, and just are used.

Changed files:

- `bin/repo-root` (new, executable)
- `scripts/repo-root.sh` (new, executable)
- `justfile` (appended recipe only)
- `scripts/tests/test_repo_root.py` (new, stdlib `unittest`)
- [README](../../../README.md), [CURRENT](../../CURRENT.md): one-sentence command mentions
- [TASK_LOGS](../../TASK_LOGS.md#2026-10-03-repo-root-command): execution entry with exact commands

## Verification

Exact commands and results are in the [task log entry](../../TASK_LOGS.md#2026-10-03-repo-root-command). Summary:

- `cd / && python3 -m unittest discover -s /tmp/brainlab-orch-claude/scripts/tests -v`: exit 0, 5 tests. These cover the real checkout from `/`, an unrelated temp dir, and a second checkout copy; a copy at a path containing spaces; extra-argument failures; the just recipe; and executable bits.
- Four mutants of the script (caller cwd, ignored arguments, usage on stdout, unquoted paths): each made the suite fail. The original was restored byte-identical.
- `just --list`, `just doctor`, `just export-tokens --help`, `sh -n`, `dash bin/repo-root`, `git diff --check`, and a no-diff check on prototype, asset, agent resource, and existing tooling paths: all exit 0 and as expected.
- Not run: `shellcheck` (not installed). No `poc-001` checks exist.

## Discoveries

- Through `just`, a failing invocation's stderr has two lines: the script's usage line, then just's own `error: Recipe repo-root failed ... exit code 2`. Direct `bin/repo-root` emits only the usage line. Stdout is empty in both cases.
- The output uses `pwd -P`, so a checkout reached through a symlinked directory prints its physical path. The existing wrappers use logical `pwd` only to locate their scripts.
- There is no repository test runner or recipe. The test runs with `python3 -m unittest discover -s scripts/tests`; adding a recipe was outside scope.

## Blockers and decisions

None.
