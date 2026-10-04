---
task: repo-root-command / coordinator
status: complete
outcome: Added `just repo-root` (bin/repo-root, scripts/repo-root.sh), independently reviewed with no findings, and fast-forwarded into local branch experiment/repo-root-20261004.
artifacts:
  - docs/mailbox/repo-root-command/coordinator.md
  - docs/mailbox/repo-root-command/implementer.md
  - docs/mailbox/repo-root-command/reviewer.md
  - docs/mailbox/repo-root-command/implementer-merge.md
  - justfile
  - bin/repo-root
  - scripts/repo-root.sh
  - scripts/test-repo-root.py
  - README.md
  - docs/TASK_LOGS.md
verification:
  - "Worker-reported, implementation at tested_revision (implementer.md): python3 scripts/test-repo-root.py -v exit 0, 3 tests OK; just test-agent-routing exit 0, 13 tests OK; just --list exit 0 with repo-root recipe; sh -n on both shell files exit 0; git diff --check and protected-path diff empty; modes 100755/100644."
  - "Worker-reported, independent review (reviewer.md): same suites rerun (3 OK, 13 OK), just --list, and a 24-probe CLI harness covering no args, one/multiple/empty-string args, absolute invocation from / and a temp dir, the space-containing worktree path, and a copied checkout without Git metadata; all passed."
  - "Worker-reported, post-merge at delivered_revision (implementer-merge.md): implementation diff vs reviewed_revision empty; python3 scripts/test-repo-root.py -v exit 0, 3 tests OK; /tmp/brainlab-repo-root-20261004/bin/repo-root from / exit 0, one line, empty stderr; just repo-root exit 0, one line; just repo-root extra exit 1, empty stdout, stderr 'Usage: repo-root' plus just's recipe-failure line."
  - "Each worker ran the ruach-handoff validator on its own report: exit 0, ok true, no diagnostics. The Coordinator ran no checks itself; all results above are worker evidence."
review:
  - "Independent Reviewer, one round on reviewed_revision: pass, no blocking or optional findings."
discoveries:
  - "Root resolves from the script's physical location, not Git or caller cwd. Invoking through an external symlink to the bin/repo-root file is unsupported (a symlinked checkout directory works); this is outside the stated contract."
  - "With a deleted caller cwd, stdout and exit status are correct but the shell prints startup warnings on stderr."
  - "Launcher note: `just agent-routing start` failed with dependencies_missing when run from this checkout (ruach-herdr node_modules not installed here); it worked when run from the implementation worktree after `bun install --frozen-lockfile` in its skill directory."
blockers: []
baseline: e66b4f588a9db0c0f72e5ed3f276bf458c68e93f
candidate_revision: 7ec8e4b3841282e9bf71107cb1c6fb480629a98f
tested_revision: 7ec8e4b3841282e9bf71107cb1c6fb480629a98f
reviewed_revision: 7ec8e4b3841282e9bf71107cb1c6fb480629a98f
delivered_revision: a2b23ae422f47c70cdbc637ada9e914e1678f6e9
evidence_revision: e99bd029b0a475a0e37c754bc3a67939649bc66b
---

Author: Coordinator (Claude). Date: 2026-10-04. Workflow: ruach-workflow-feature (Scout and Architect not needed). Destination is the local branch `experiment/repo-root-20261004` only. Nothing was pushed, published or deployed, and master and the main checkout were not touched. `a2b23ae` is the fast-forward delivery: implementation `7ec8e4b` plus two commits that only add evidence. `e99bd02` adds the merge report. This report does not state the SHA of the commit that adds it.

## Delivered behavior

- `just repo-root` with no arguments, or `bin/repo-root` by absolute path from any cwd, prints exactly one line with the absolute physical checkout root and exits 0. This includes checkout paths that contain spaces.
- Any argument, including an empty string, exits 1 and prints `Usage: repo-root` on stderr with nothing on stdout.
- `scripts/test-repo-root.py` adds three black-box tests. README documents the command and TASK_LOGS records the execution. No dependencies were added, and existing commands and prototype code are unchanged.

## Workers and reports

Both workers ran GPT-6.1-Sol/high (codex) through `just agent-routing start`, in the worktree `/tmp/brainlab repo-root impl` on branch `task/repo-root-command`. The worktree path contains spaces on purpose.

| Worker | Work | Report |
| --- | --- | --- |
| repo-root-impl | Implementation and tests (`7ec8e4b`); fast-forward merge and post-merge checks | [implementer.md](implementer.md), [implementer-merge.md](implementer-merge.md) |
| repo-root-review | Independent review of `7ec8e4b`: pass | [reviewer.md](reviewer.md) |

## Remaining

- No blockers.
- The routing suite and prototype builds were not rerun after the merge, because the delivered implementation is identical to the reviewed revision.
- The worktree `/tmp/brainlab repo-root impl` and branch `task/repo-root-command` were left in place for the user to remove.
