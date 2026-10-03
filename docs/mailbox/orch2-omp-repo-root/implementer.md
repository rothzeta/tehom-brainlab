```
task_id: orch2-omp-repo-root
role: implementer
phase: merge
status: complete
revision: 5895347b88c62031fa564f22ce8eeeb172610651
report: docs/mailbox/orch2-omp-repo-root/implementer.md
verification: passed
tested_revision: 5895347b88c62031fa564f22ce8eeeb172610651
review: no-blockers
destination: experiment/orch2-omp-delivery
delivered_revision: 5895347b88c62031fa564f22ce8eeeb172610651
needs_decision: false
blockers: none
```

# `just repo-root` — merge report

## Review confirmation

Read [`docs/mailbox/orch2-omp-repo-root/reviewer.md`](reviewer.md) directly (not taken on summary). Reviewer's structured block: `role: reviewer`, `status: complete`, `revision: b4357d25b00441f9696c822a21bd4623afb426b1`, `verification: passed`, `review: no-blockers`, `blockers: none`. The Reviewer independently re-ran the full test suite and every manual acceptance check (including its own freshly built space-in-path fixture) against `candidate/orch2-omp-repo-root` at `b4357d2`, confirmed in-scope-only file changes, and reported no material findings — carried forward here as `review: no-blockers`.

## Pre-merge checks

- `git rev-parse experiment/orch2-omp-delivery` → `ccd0668c25af53d72a55c2148311b122d64ae036` — unchanged since the candidate was prepared, confirmed directly with `git` before merging.
- `git rev-parse candidate/orch2-omp-repo-root` → `640dcc97940f96265e5d62506ab3ce89d140c869` (tip after the Reviewer's own report commit `640dcc9`, on top of implementation `3d11154` and the Implementer's own report `b4357d2`).

## Merge

```
$ git checkout experiment/orch2-omp-delivery
$ git merge --ff-only candidate/orch2-omp-repo-root
Updating ccd0668..640dcc9
Fast-forward
 README.md                                       |   2 +-
 bin/repo-root                                   |   8 ++
 docs/mailbox/orch2-omp-repo-root/implementer.md | 119 ++++++++++++++++++++
 docs/mailbox/orch2-omp-repo-root/reviewer.md    | 141 ++++++++++++++++++++++++
 justfile                                        |   4 +
 scripts/repo-root.sh                            |   8 ++
 scripts/tests/test_repo_root.py                 |  99 +++++++++++++++++
 7 files changed, 380 insertions(+), 1 deletion(-)
```

Fast-forward, no conflicts (destination had not diverged from the candidate's base), consistent with the task's preference. `experiment/orch2-omp-delivery` now points at `640dcc9`.

## Post-merge documentation commit

Added a dated `docs/TASK_LOGS.md` entry (`## 2026-10-03 just repo-root command`) and a summary paragraph in `docs/CURRENT.md`, both linking this report and the Reviewer's report. Committed on `experiment/orch2-omp-delivery`:

```
$ git add docs/TASK_LOGS.md docs/CURRENT.md
$ git commit -m "Record just repo-root merge in TASK_LOGS and CURRENT"
5895347b88c62031fa564f22ce8eeeb172610651
```

Final `experiment/orch2-omp-delivery` tip after this step: `5895347b88c62031fa564f22ce8eeeb172610651`.

## Post-merge re-verification (on `experiment/orch2-omp-delivery` at `5895347`)

```
$ git branch --show-current
experiment/orch2-omp-delivery
$ git rev-parse HEAD
640dcc97940f96265e5d62506ab3ce89d140c869   # (prior to the docs commit; content identical to 5895347 for the command itself)

$ python3 scripts/tests/test_repo_root.py -v
test_absolute_invocation_from_unrelated_cwd ... ok
test_checkout_path_containing_space_resolves_correctly ... ok
test_extra_argument_rejected_via_bin_entry_point ... ok
test_extra_argument_rejected_via_script_implementation_directly ... ok
test_no_args_prints_this_checkouts_root ... ok

Ran 5 tests in 0.029s

OK

$ just repo-root
/tmp/brainlab-orch2-omp
$ echo $?
0

$ just --list
Available recipes:
    default             # List repository commands.
    doctor              # Inspect development tools and Docker daemon access.
    export-tokens *args # Export registered SVG tokens as PNGs (requires Python and CairoSVG).
    repo-root           # Print this checkout's absolute repository root.
```

All re-verification passed on the merged destination branch; merged content is unchanged from the reviewed candidate (the merge was a pure fast-forward, so no diff exists between `b4357d2`/`640dcc9` content and the merged state).

## Scope

Only `docs/TASK_LOGS.md` and `docs/CURRENT.md` were edited in the post-merge documentation commit, plus this report update. No other file was touched; the merge commit itself carries only the already-reviewed candidate content. `master` and all other branches/worktrees were not touched.

## Blockers

None.

---

```
task_id: orch2-omp-repo-root
role: implementer
phase: implementation
status: complete
revision: 3d11154cb2e35a4963bb5e77824b00ad2207a810
report: docs/mailbox/orch2-omp-repo-root/implementer.md
verification: passed
tested_revision: 3d11154cb2e35a4963bb5e77824b00ad2207a810
review: not-run
destination: candidate/orch2-omp-repo-root
delivered_revision: null
needs_decision: false
blockers: none
```

# `just repo-root` — implementation report

- **Task:** `orch2-omp-repo-root`.
- **Branch:** `candidate/orch2-omp-repo-root`, created from `experiment/orch2-omp-delivery` at `ccd0668c25af53d72a55c2148311b122d64ae036`.
- **Commit:** `3d11154cb2e35a4963bb5e77824b00ad2207a810` — "Add just repo-root command with bin/scripts convention and tests".
- `experiment/orch2-omp-delivery` was left untouched at `ccd0668`; no merge was performed.

## Changed files

- `bin/repo-root` (new) — entry point. Resolves its own install location via `CDPATH= cd -- "$(dirname -- "$0")/.." && pwd` (no `git`, no cwd dependence), rejects any argument with a usage message on stderr and exit 1, otherwise `exec`s into `scripts/repo-root.sh "$@"`, preserving argument boundaries and exit codes — matches `bin/doctor` exactly.
- `scripts/repo-root.sh` (new) — implementation. Independently rejects any argument the same way (does not rely on `bin/repo-root` alone to enforce the zero-arg contract), otherwise resolves and prints its own checkout root with a trailing newline, nothing else.
- `justfile` — added a thin `repo-root:` recipe (`@./bin/repo-root`) between `doctor` and `export-tokens`, following the existing recipe-comment style.
- `scripts/tests/test_repo_root.py` (new; `scripts/tests/` created) — stdlib-only `unittest` black-box acceptance test, subprocess-driven per ADR-0006/ruach-testing.
- `README.md` — the `just`/command-surface paragraph (previously mentioning `just doctor`/`just export-tokens`) now also mentions `just repo-root`, same terse style, same sentence position.

## ADR-0005 review decision

Read `docs/adr/0005-repository-management-and-tooling.md` in full before implementing. It already governs this change generically: "Existing `doctor` and `export-tokens` recipes illustrate the convention" plus the standing `justfile → bin/ → scripts/` contract, the "recipes only when implementations exist" rule, and the "update relevant READMEs" consequence. `repo-root` follows that same convention exactly and required no new rule. **Decision: no ADR-0005 edit made** — the existing text already covers it generically, consistent with the task's guidance to use judgment here.

## Test file: coverage of required cases

`scripts/tests/test_repo_root.py`, class `RepoRootTest`:

1. `test_no_args_prints_this_checkouts_root` — no-arg run from the repo root: exactly one stdout line, equal (via `realpath`) to this checkout's root, exit 0.
2. `test_absolute_invocation_from_unrelated_cwd` — invokes `bin/repo-root` by absolute path with `cwd` set to a fresh tempdir: same one-line/root/exit-0 assertions.
3. `test_checkout_path_containing_space_resolves_correctly` — builds a minimal `bin/` + `scripts/` copy (just the two files under test, chmod +x) under a temp directory whose name contains a space, invokes the copied `bin/repo-root` by absolute path from a second unrelated tempdir, and asserts the printed path equals that temp checkout's root and contains a space; exit 0.
4. `test_extra_argument_rejected_via_bin_entry_point` and `test_extra_argument_rejected_via_script_implementation_directly` — extra argument at each layer independently: nonzero exit, empty stdout, nonempty stderr.

No weakening or special-casing: all assertions are on the subprocess's real stdout/stderr/exit code, not internals.

## Verification performed (exact commands and results)

All run from `/tmp/brainlab-orch2-omp` at commit `3d11154` unless noted.

1. **New test file directly:**
   ```
   $ python3 scripts/tests/test_repo_root.py -v
   test_absolute_invocation_from_unrelated_cwd ... ok
   test_checkout_path_containing_space_resolves_correctly ... ok
   test_extra_argument_rejected_via_bin_entry_point ... ok
   test_extra_argument_rejected_via_script_implementation_directly ... ok
   test_no_args_prints_this_checkouts_root ... ok

   Ran 5 tests in 0.027s

   OK
   ```

2. **No-arg run from repo root:**
   ```
   $ ./bin/repo-root
   /tmp/brainlab-orch2-omp
   $ echo $?
   0
   ```

3. **Absolute path from an unrelated cwd (`/tmp`):**
   ```
   $ (cd /tmp && /tmp/brainlab-orch2-omp/bin/repo-root)
   /tmp/brainlab-orch2-omp
   $ echo $?
   0
   ```

4. **Extra argument:**
   ```
   $ ./bin/repo-root extra
   (stdout empty)
   stderr: usage: repo-root
   $ echo $?
   1
   ```

5. **`just repo-root` from the repo root:**
   ```
   $ just repo-root
   /tmp/brainlab-orch2-omp
   $ echo $?
   0
   ```

6. **`just --list`:**
   ```
   $ just --list
   Available recipes:
       default             # List repository commands.
       doctor              # Inspect development tools and Docker daemon access.
       export-tokens *args # Export registered SVG tokens as PNGs (requires Python and CairoSVG).
       repo-root           # Print this checkout's absolute repository root.
   ```
   `doctor` and `export-tokens` remain listed unchanged; `repo-root` is listed alongside them.

All verification passed; nothing was skipped.

## Discoveries

- No prior `scripts/tests/` directory existed; created it as in-scope per the task.
- No existing Python test files in the repo to match conventions against (only `scripts/export-token-pngs.py` implementation script existed); used a standard stdlib `unittest` layout consistent with ADR-0006/ruach-testing (subprocess-driven black-box assertions on observable stdout/stderr/exit code only).
- `sh` on this host resolves to `dash`; `cd --` followed by `pwd` does not re-resolve symlinks (POSIX logical behavior), matching `bin/doctor`'s existing resolution technique and requiring no symlink-specific handling for the space-in-path case.

## Blockers

None.
