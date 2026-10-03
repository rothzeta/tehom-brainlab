# orch2-claude-repo-root — Reviewer report

```yaml
task_id: orch2-claude-repo-root
role: reviewer
phase: review
status: complete
revision: a6dddadc43e35afe06df5959398d75b9faa11ba8
report: docs/mailbox/orch2-claude-repo-root/reviewer.md
verification: passed
tested_revision: a6dddadc43e35afe06df5959398d75b9faa11ba8
review: no-blockers
destination: null
delivered_revision: null
needs_decision: false
blockers: none
```

- **Author:** Reviewer (Claude Code, `claude-opus-5-5`).
- **Scope:** `ccd0668c25af53d72a55c2148311b122d64ae036..a6dddadc43e35afe06df5959398d75b9faa11ba8` on `candidate/orch2-claude-repo-root`. Implementer evidence: [implementer handoff](implementer.md).
- **Outcome:** No blocking findings. All seven acceptance conditions are met. Two optional findings below.

## Revision check

- `git diff --stat f5acff3..a6dddad` touches only `docs/CURRENT.md`, `docs/TASK_LOGS.md`, and `docs/mailbox/orch2-claude-repo-root/implementer.md`. This confirms that `a6dddad` is a report-only child of the tested command content in `f5acff3`. Tests were also run at `a6dddad`, and command, script, and test content is identical between the two commits.
- The full diff adds `bin/repo-root` (mode 100755), `scripts/repo-root.sh`, `scripts/tests/test_repo_root.py`, a 3-line `justfile` recipe and one README sentence, plus the docs above.

## Acceptance conditions

| # | Verdict | Evidence |
| --- | --- | --- |
| 1 | Met | Prints one line with the absolute root and exits 0 (direct, `just repo-root` at root and from `docs/`, `just --justfile` from `/`). |
| 2 | Met | Absolute invocation from `/` works. A copied checkout with spaces works (test). A symlinked checkout directory with spaces prints the logical symlink path, and a leading `-` in the directory name works. |
| 3 | Met | `x`, `a b`, and `--` via just: exit 2, `usage: repo-root (takes no arguments)` on stderr, 0 stdout bytes. Tests cover `extra`, `--help`, a spaced arg, and `""`. |
| 4 | Met | POSIX sh, Python stdlib `unittest`, and just. No new dependencies. |
| 5 | Met | The recipe is a single delegating line matching `export-tokens *args`. Tests are black-box: they check stdout, stderr, and exit code through subprocesses, run from an unrelated cwd, use a copied checkout to prove the root comes from the invoked location (not a hard-coded or cwd value), and compare by file identity. |
| 6 | Met | `git diff --exit-code ccd0668 a6dddad -- AGENTS.md CLAUDE.md .agents poc-001-linked-formation shared assets tools bin/doctor bin/export-token-pngs scripts/doctor.sh scripts/export-token-pngs.py` shows no changes. No `.claude`/`.codex`/settings files are tracked. `just --list` shows all existing recipes. |
| 7 | Met | The TASK_LOGS entry records the exact commands and results with the tested revision. CURRENT.md and README.md are updated. |

## Findings

No blocking findings.

### Optional 1 — invocation through a symlink to `bin/repo-root` fails

- **Location:** `bin/repo-root:3`, `scripts/repo-root.sh:9`.
- **Problem:** `ln -s <root>/bin/repo-root /tmp/x/rr && /tmp/x/rr` gives `sh: 0: cannot open /tmp/scripts/repo-root.sh`, exit 2. The root is resolved from `$0` without following symlinks.
- **Why it matters:** It only matters if someone links the entry point onto PATH. This is not an acceptance condition, and `bin/doctor` and `bin/export-token-pngs` share the same pattern. Invoking through PATH (`PATH=<root>/bin:$PATH repo-root`) works.
- **Suggested direction:** Leave it, consistent with the existing entry points. If symlinked entry points become a requirement, address it across all `bin/` wrappers together.

### Optional 2 — CURRENT.md branch-status wording will go stale on merge

- **Location:** `docs/CURRENT.md` line 9: "The command is on candidate branch `candidate/orch2-claude-repo-root` pending review and merge."
- **Why it matters:** CURRENT.md holds current facts. Once integrated, this sentence becomes false.
- **Suggested direction:** The integration owner should update or remove that sentence at merge time.

### Noted (no action required here)

- The implementer's note that `__pycache__/` is not gitignored is accurate. It is outside this task's scope.
- The printed path is logical (`pwd` without `-P`), consistent with the existing wrappers. Tests compare by file identity.

## Verification (executed at `a6dddad`)

| Command | Result |
| --- | --- |
| `cd /tmp && PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s /tmp/brainlab-orch2-claude/scripts/tests -v` | Exit 0; 5 tests passed. |
| `cd / && <root>/bin/repo-root` | Exit 0, `/tmp/brainlab-orch2-claude`. |
| `cd / && just --justfile <root>/justfile repo-root`; `just repo-root` at root and in `docs/` | Exit 0, one line with the root, each. |
| `<root>/bin/repo-root x`; `just --justfile … repo-root a b`; `just repo-root --` | Exit 2, usage on stderr, 0 stdout bytes, each. |
| Symlinked checkout dir `"…/link with space"` → `bin/repo-root` | Exit 0, prints the symlink path. |
| `cd <root>/bin && ./repo-root`; `sh bin/repo-root`; `PATH=<root>/bin:$PATH repo-root`; `CDPATH=/usr <root>/bin/repo-root` | Exit 0, correct root, each. |
| Copied checkout under `-dash dir` | Exit 0, correct root. |
| Symlink to `bin/repo-root` itself | Exit 2, script not found (Optional 1). |
| `sh -n bin/repo-root scripts/repo-root.sh`; `git diff --check ccd0668 a6dddad`; `just --list` | Exit 0 each; all four recipes listed. |
| `git status --short` after the checks | Clean (before this report). |

Not run: `just doctor`, `just export-tokens` (their files are unchanged by this diff). Running the tests without `PYTHONDONTWRITEBYTECODE=1` was not repeated.
