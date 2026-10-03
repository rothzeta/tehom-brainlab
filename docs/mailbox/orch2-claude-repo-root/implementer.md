# orch2-claude-repo-root — Implementer handoff

```yaml
task_id: orch2-claude-repo-root
role: implementer
phase: implement + verify
status: complete
revision: report-only commit adding this file on candidate/orch2-claude-repo-root (direct child of f5acff3; exact SHA in the terminal handoff)
report: docs/mailbox/orch2-claude-repo-root/implementer.md
verification: passed
tested_revision: f5acff3a666aad6033ce5577b2f01e0288a30fbf
review: not-run
destination: null
delivered_revision: null
needs_decision: false
blockers: none
```

- **Author:** Implementer (Claude Code, `claude-opus-5-5`).
- **Source revision:** `ccd0668c25af53d72a55c2148311b122d64ae036` on `experiment/orch2-claude-delivery`.
- **Candidate branch:** `candidate/orch2-claude-repo-root`; not merged, not pushed.
- **Outcome:** `just repo-root` and `bin/repo-root` print the checkout root as one absolute line and reject any argument with a usage message on stderr, no stdout, and exit 2.

## Commits

| SHA | Content |
| --- | --- |
| `f5acff3a666aad6033ce5577b2f01e0288a30fbf` | Tested command and test content: `bin/repo-root`, `scripts/repo-root.sh`, `scripts/tests/test_repo_root.py`, `justfile` recipe, README sentence |
| report-only child commit | `docs/CURRENT.md`, `docs/TASK_LOGS.md`, this report. No command, script, justfile, or test file changes relative to `f5acff3` (`git diff --stat f5acff3 HEAD -- bin scripts justfile` is empty). |

## Changes

- `bin/repo-root`: same pattern as `bin/doctor`; resolves its checkout from `$0` and `exec`s the script with arguments preserved.
- `scripts/repo-root.sh`: POSIX sh; with any argument prints `usage: repo-root (takes no arguments)` to stderr and exits 2; otherwise prints `cd "$(dirname "$0")/.." && pwd`. Paths are quoted, so spaces work.
- `justfile`: `repo-root *args: @./bin/repo-root "$@"` — forwards arguments so the script rejects them (existing `set positional-arguments`).
- `scripts/tests/test_repo_root.py`: stdlib `unittest`, black-box via subprocess (stdout, stderr, exit code). Copies `bin/`, `scripts/`, and `justfile` into a temp directory whose name contains spaces and runs from a separate unrelated cwd.
- `README.md`: one sentence documenting the command and how to run its checks.

## Verification

| Command | Result |
| --- | --- |
| `cd /tmp && PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s /tmp/brainlab-orch2-claude/scripts/tests -v` at `f5acff3` | Exit 0; 5/5 passed (direct from unrelated cwd; spaced-path copy; extra args `extra`, `--help`, `"two words" second`, `""`; just recipe for real and spaced copies; just with extra arg). |
| Same suite with the script mutated to plain `pwd`, then with rejection disabled (pre-commit, restored afterwards) | 7 and 5 failures — checks detect wrong root and accepted arguments. |
| `cd / && /tmp/brainlab-orch2-claude/bin/repo-root` / with `a b` | Exit 0 `/tmp/brainlab-orch2-claude` / exit 2, usage on stderr, 0 stdout bytes. |
| `cd / && just --justfile /tmp/brainlab-orch2-claude/justfile repo-root` | Exit 0, one line with the root. |
| `just --list`; `just doctor`; `just export-tokens --help` | Exit 0 each; existing recipes intact. |
| `sh -n bin/repo-root scripts/repo-root.sh`; `git diff --check ccd0668 HEAD` | Exit 0 each. |

Not run: an actual token PNG export (optional CairoSVG dependency; only `--help` was exercised). No prior repository test suite existed. Independent review not run.

## Discoveries

- `.gitignore` does not ignore `__pycache__/`; running the tests without `PYTHONDONTWRITEBYTECODE=1` leaves `scripts/tests/__pycache__/` untracked. Not changed (outside scope); consider adding an ignore rule.
- The printed path is logical (`pwd` without `-P`), consistent with the existing entry points; symlinked parents are not resolved. Tests compare by file identity, so either form would pass.
