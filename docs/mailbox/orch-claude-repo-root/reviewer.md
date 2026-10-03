# Repo-root command — Reviewer

- Task: `orch-claude-repo-root`; author/role: Claude, Reviewer (worker `oc-claude-review`).
- Date: 2026-10-03.
- Status: `complete`.
- Reviewed revision: `ccd0668c25af53d72a55c2148311b122d64ae036..96ea6affa079034a2e483a607ff7320117a7717c` on `orch-claude-repo-root/candidate` (commits `d10b6cd` code and test, `96ea6af` docs, task log, and report). Tests ran against `96ea6af` with a clean working tree.
- Verdict: **approve**. No blocking findings.

## Scope reviewed

`bin/repo-root`, `scripts/repo-root.sh`, the `justfile` recipe, `scripts/tests/test_repo_root.py`, the [README](../../../README.md) and [CURRENT](../../CURRENT.md) edits, the [task log entry](../../TASK_LOGS.md#2026-10-03-repo-root-command), and the [implementer handoff](implementer.md).

## Acceptance conditions

| # | Condition | Result |
| --- | --- | --- |
| 1 | No arguments: one line, absolute root of this checkout, exit 0 | Met. The path comes from `$0`, not the caller's cwd. The output is `pwd -P`, so it is the physical path. |
| 2 | Absolute-path invocation from an unrelated cwd, including a path with spaces | Met. Covered by the tests and by probes P1, P2, and P7. |
| 3 | Extra arguments: nonzero exit, short usage on stderr, empty stdout | Met. Exit 2. `--` and the empty string are also rejected. |
| 4 | Thin just recipe delegating to `bin/repo-root` | Met. `repo-root *args: @./bin/repo-root "$@"` under the existing `set positional-arguments`. It mirrors `export-tokens`. |
| 5 | Only existing tooling | Met. POSIX `sh`, Python stdlib `unittest`, and just. Nothing was installed. |
| 6 | Existing commands and protected files preserved | Met. `git diff --name-only ccd0668..96ea6af -- AGENTS.md CLAUDE.md .agents poc-001-linked-formation assets shared tools` is empty. The justfile diff only appends a recipe. No native agent or harness config was added. `just --list`, `just doctor`, and `just export-tokens --help` exit 0. |
| 7 | Meaningful black-box tests; accurate docs and logs | Met. The tests run the real entry points as subprocesses and check stdout, stderr, and exit codes. I independently checked the TASK_LOGS and CURRENT entries against the code and my own runs, and they are accurate, including the stated limits. |

## Findings

### Blocking

None.

### Optional

1. **A symlinked entry point resolves relative to the symlink.** Location: `bin/repo-root:3` and `scripts/repo-root.sh:10`. Problem: `$0` is not resolved through symlinks. A link such as `~/bin/repo-root -> <checkout>/bin/repo-root` fails with `sh: 0: cannot open <link-dir>/../scripts/repo-root.sh` and exit 2 (probe P9). Why it matters: it is not required by the acceptance conditions. It matches the existing `bin/doctor` pattern, and the implementer already documented it as a limit. A user who puts the command on PATH with a symlink will hit it. Direction: leave as is for consistency, or resolve `$0` with `readlink -f` later if the convention ever changes for all wrappers.
2. **Running the tests leaves an untracked `scripts/tests/__pycache__/`.** Location: `.gitignore` has no `__pycache__/` entry. Problem: after the test command, `git status` shows `?? scripts/tests/__pycache__/`. Why it matters: it is a minor hygiene risk of committing bytecode by accident. Direction: add `__pycache__/` to `.gitignore`, or run the tests with `PYTHONDONTWRITEBYTECODE=1`. Either could be out of this task's scope. I removed the directory after my runs.
3. **`test_entry_points_are_executable` checks an implementation detail.** Location: `scripts/tests/test_repo_root.py:76-78`. The other tests already execute both files directly, which covers the behavior. This one is harmless but redundant.
4. **Logical vs. physical paths.** Location: `bin/repo-root:3` uses `pwd`; `scripts/repo-root.sh:10` uses `pwd -P`. This is intentional and documented. Through a symlinked checkout directory, the output is the physical path (probe P8), which is a valid absolute path. No change is needed. This note is for awareness only.

## Verification

All commands were run on 2026-10-03 at `96ea6af`.

| Command | Result |
| --- | --- |
| `cd / && python3 -m unittest discover -s /tmp/brainlab-orch-claude/scripts/tests -v` | Exit 0; 5 tests OK (0.088s); `test_just_recipe` ran rather than being skipped. |
| P1: from an unrelated scratch cwd, `/tmp/brainlab-orch-claude/bin/repo-root` | Exit 0; `/tmp/brainlab-orch-claude`. |
| P2: copied `bin`, `scripts`, and `justfile` to `<scratch>/odd dir/my checkout`; ran its `bin/repo-root` piped through `od -c` | Exit 0; exactly `<scratch>/odd dir/my checkout\n`, a single line. |
| P3: `bin/repo-root x`; `bin/repo-root --` | Exit 2; stdout empty; stderr `usage: repo-root (takes no arguments)`. |
| P4: `just --justfile "<scratch>/odd dir/my checkout/justfile" repo-root a b` from an unrelated cwd | Exit 2; stdout empty; stderr shows the usage line, then just's `error: Recipe repo-root failed on line 17 with exit code 2`. |
| P5: `cd docs && just repo-root`; `just --list`; `just export-tokens --help`; `just doctor` | `/tmp/brainlab-orch-claude`, exit 0. The list shows `default`, `doctor`, `export-tokens`, and `repo-root`. The other two recipes exit 0. |
| P6: `../bin/repo-root` and `sh ../bin/repo-root` from `docs/`; `PATH=<root>/bin:$PATH repo-root` from scratch | All print `/tmp/brainlab-orch-claude`, exit 0. |
| P7: `CDPATH=/ bin/repo-root` from a cwd named `-x` | Exit 0; the correct root. |
| P8: through a symlink to the spaces checkout copy | Prints the physical path of the copy. |
| P9: through a symlink to `bin/repo-root` placed outside the checkout | Exit 2; `cannot open .../scripts/repo-root.sh` (optional finding 1). |
| Mutation: copied `bin`, `scripts`, and `justfile` to scratch, appended `; echo extra` to the output line of the copied `repo-root.sh`, and ran the copied suite | `FAILED (failures=7)`, so the suite detects extra output. A second mutant, printing `$PWD`, was malformed by my `sed` quoting. It also failed (`failures=6`), but I do not count it as clean evidence. The implementer's four mutants are recorded in the task log and were not re-run. |
| `git diff --check ccd0668..96ea6af` | Exit 0. |
| Protected-path `git diff --name-only` (condition 6) | Empty. |

Scratch fixtures were removed. The working tree contains only this report as an uncommitted file.

Not run or not verified: `shellcheck` (not installed); other platforms and shells (only `/bin/sh`, which is dash here, was used); paths containing newlines.
