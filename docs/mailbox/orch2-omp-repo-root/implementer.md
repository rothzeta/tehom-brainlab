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
