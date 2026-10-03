```
task_id: orch2-omp-repo-root
role: reviewer
phase: review
status: complete
revision: b4357d25b00441f9696c822a21bd4623afb426b1
report: docs/mailbox/orch2-omp-repo-root/reviewer.md
verification: passed
tested_revision: b4357d25b00441f9696c822a21bd4623afb426b1
review: no-blockers
destination: candidate/orch2-omp-repo-root
delivered_revision: null
needs_decision: false
blockers: none
```

# `just repo-root` — review report

## Reviewed revision

- Branch: `candidate/orch2-omp-repo-root`.
- Tip commit at the start of review: `3d11154cb2e35a4963bb5e77824b00ad2207a810` ("Add just repo-root command with bin/scripts convention and tests").
- Confirmed via `git rev-parse HEAD` / `git log --oneline -5` that the Implementer's own handoff commit `b4357d25b00441f9696c822a21bd4623afb426b1` ("Add implementer handoff report for orch2-omp-repo-root") is also present and is the actual branch tip I reviewed against. `git status --porcelain` was clean (no uncommitted changes) before I began.
- Base for comparison: `ccd0668c25af53d72a55c2148311b122d64ae036` (tip of `experiment/orch2-omp-delivery`, confirmed unmodified by this branch per the Implementer's own report).

## Diff reviewed

`git diff ccd0668..b4357d2 --stat`:

```
 README.md                                       |   2 +-
 bin/repo-root                                   |   8 ++
 docs/mailbox/orch2-omp-repo-root/implementer.md | 119 ++++++++++++++++++++++++
 justfile                                        |   4 +
 scripts/repo-root.sh                            |   8 ++
 scripts/tests/test_repo_root.py                 |  99 ++++++++++++++++++++
 6 files changed, 239 insertions(+), 1 deletion(-)
```

Read every changed file in full: `bin/repo-root`, `scripts/repo-root.sh`, `scripts/tests/test_repo_root.py`, `justfile`, the README diff region, `docs/adr/0005-repository-management-and-tooling.md`, and the existing `bin/doctor` / `scripts/doctor.sh` pair for convention comparison.

## Independent verification performed

1. **Test suite**, from repo root:
   ```
   $ python3 scripts/tests/test_repo_root.py -v
   test_absolute_invocation_from_unrelated_cwd ... ok
   test_checkout_path_containing_space_resolves_correctly ... ok
   test_extra_argument_rejected_via_bin_entry_point ... ok
   test_extra_argument_rejected_via_script_implementation_directly ... ok
   test_no_args_prints_this_checkouts_root ... ok

   Ran 5 tests in 0.118s

   OK
   ```

2. **AC1 — no-args from repo root:**
   ```
   $ ./bin/repo-root; echo "exit=$?"
   /tmp/brainlab-orch2-omp
   exit=0
   ```

3. **AC2 — absolute-path invocation from an unrelated cwd (`/tmp`):**
   ```
   $ (cd /tmp && /tmp/brainlab-orch2-omp/bin/repo-root); echo "exit=$?"
   /tmp/brainlab-orch2-omp
   exit=0
   ```

4. **AC3 — checkout path containing spaces**, built independently of the shipped test's own fixture (fresh temp dirs, own names, own assertion):
   ```
   $ PARENT=$(mktemp -d "/tmp/reviewer check XXXXXX")
   $ CHECKOUT="$PARENT/has space"
   $ mkdir -p "$CHECKOUT/bin" "$CHECKOUT/scripts"
   $ cp bin/repo-root "$CHECKOUT/bin/repo-root"; cp scripts/repo-root.sh "$CHECKOUT/scripts/repo-root.sh"
   $ chmod +x "$CHECKOUT/bin/repo-root" "$CHECKOUT/scripts/repo-root.sh"
   $ cd "$(mktemp -d /tmp/unrelated-XXXXXX)"
   $ OUT=$("$CHECKOUT/bin/repo-root"); echo "printed=[$OUT] exit=$?"
   printed=[/tmp/reviewer check tkDjk2/has space] exit=0
   ```
   Printed path exactly equals the constructed checkout root (`/tmp/reviewer check tkDjk2/has space`), confirming correct resolution despite the space in both the parent and leaf directory names, invoked from an unrelated cwd.

5. **AC4 — extra argument, both layers:**
   ```
   $ out=$(./bin/repo-root extra 2>/tmp/repo-root-stderr.txt); ec=$?
   $ echo "stdout=[$out]"; cat /tmp/repo-root-stderr.txt; echo "exit=$ec"
   stdout=[]
   usage: repo-root
   exit=1

   $ out2=$(scripts/repo-root.sh extra 2>/tmp/repo-root-stderr2.txt); ec2=$?
   stdout=[]
   usage: repo-root
   exit=1
   ```
   Empty stdout, nonempty one-line stderr diagnostic, nonzero exit — at both the `bin/` entry point and the `scripts/` implementation independently (the implementation does not rely solely on the entry point to reject extra args).

6. **AC5 — convention match.** Compared `bin/repo-root` / `scripts/repo-root.sh` byte-for-byte against `bin/doctor` / `scripts/doctor.sh`:
   - `bin/repo-root` resolves its own location with `CDPATH= cd -- "$(dirname -- "$0")/.." && pwd` — identical technique to `bin/doctor`, depends on neither cwd nor git.
   - `bin/repo-root` execs into `scripts/repo-root.sh "$@"` via `exec sh "…" "$@"` — identical pattern to `bin/doctor`'s `exec sh "$repo_root/scripts/doctor.sh" "$@"`.
   - Matches ADR-0005 §Decision/Consequences: thin recipe → `bin/` entry point resolving its own path → `scripts/` implementation; argument boundaries and exit codes preserved.
   - `justfile` recipe is a one-line delegation (`@./bin/repo-root`), consistent with the `doctor:`/`export-tokens` recipes, placed between them per the Implementer's own description — confirmed by direct read.
   - `just repo-root` and `just --list` reran independently and produced output matching the Implementer's claims (see below).

7. **`just` integration**, reran independently:
   ```
   $ just repo-root; echo "exit=$?"
   /tmp/brainlab-orch2-omp
   exit=0
   $ just --list
   Available recipes:
       default             # List repository commands.
       doctor              # Inspect development tools and Docker daemon access.
       export-tokens *args # Export registered SVG tokens as PNGs (requires Python and CairoSVG).
       repo-root           # Print this checkout's absolute repository root.
   ```

8. **AC6 — scope.** `git diff ccd0668..HEAD --stat` (reproduced above) touches exactly: `README.md`, `bin/repo-root`, `justfile`, `scripts/repo-root.sh`, `scripts/tests/test_repo_root.py`, and `docs/mailbox/orch2-omp-repo-root/implementer.md`. No edits to `AGENTS.md`, `CLAUDE.md`, canonical `.agents/agents/`/`.agents/skills/`, `poc-001-linked-formation/`, `assets/`, `shared/`, or `tools/`. In scope as declared.

## Test quality against `ruach-testing`

`scripts/tests/test_repo_root.py` is a stdlib-only `unittest`, subprocess-driven, black-box acceptance suite:

- Every assertion targets the subprocess's real `stdout`/`stderr`/`returncode` — no internal state, no mocking, no source-text assertions.
- Each test maps to a distinct declared contract clause (AC1–AC4), including both positive (root printed, exit 0) and negative (extra arg rejected at both layers) cases.
- The space-in-path test constructs its own temporary checkout rather than asserting against this repo's own (space-free) path, so it actually exercises the contractual requirement rather than coincidentally passing.
- No padding, no tautological assertions, no pinned incidental output — `len(lines) == 1`, `isabs`, exact `realpath` equality, and nonzero/empty/nonempty exit-code/stdout/stderr checks are all contract-relevant.
- Both `bin/repo-root` and `scripts/repo-root.sh` are tested for the extra-argument rejection independently, matching the Implementer's claim that the script does not rely solely on the entry point for that contract clause — verified true by reading both files (each has its own independent `if [ "$#" -ne 0 ]` guard).

No test-quality findings.

## Findings

No material findings; all declared acceptance conditions pass independent re-verification, the test suite passes, and the change is in scope with no unnecessary complexity observed. The implementation is the minimal thin `bin/` → `scripts/` delegation already established by `doctor`, with explicit, duplicated (not redundant — defense in depth across layers) argument-count validation at both layers.

Minor, non-blocking observations (neither affects the declared contract, not raised as findings requiring action):

- `bin/repo-root`'s own `if [ "$#" -ne 0 ]` guard is technically redundant given `scripts/repo-root.sh` also enforces it and `bin/repo-root` forwards `"$@"` unconditionally either way — but this exactly mirrors the project's apparent intent (each layer independently correct, per the Implementer's own stated rationale) rather than being accidental duplication, and matches a defense-in-depth posture explicitly chosen and documented. Not a defect.
- No ADR-0005 edit was made for this change; I agree with the Implementer's read that the ADR already covers this pattern generically ("Existing `doctor` and `export-tokens` recipes illustrate the convention"), so no ADR update was required.
