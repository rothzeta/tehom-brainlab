---
task: repo-root-command
status: complete
outcome: Added script-relative repo-root command; all assigned behavior checks and existing routing tests pass on task/repo-root-command.
role: implementer
worker: repo-root-impl
artifacts:
  - docs/mailbox/repo-root-command/implementer.md
  - docs/TASK_LOGS.md
  - README.md
  - justfile
  - bin/repo-root
  - scripts/repo-root.sh
  - scripts/test-repo-root.py
verification:
  - "python3 scripts/test-repo-root.py -v: exit 0, three black-box tests pass"
  - "Six captured CLI probes: required output, exit codes, line counts and argument rejection pass"
  - "just --list: exit 0, repo-root recipe and doc comment present"
  - "just test-agent-routing: exit 0, 13 existing tests pass using stubs"
  - "sh -n bin/repo-root scripts/repo-root.sh: exit 0, no output"
  - "Committed whitespace, protected-content diff, executable mode and branch checks pass"
  - "ruach-handoff validator with explicit --repo: exit 0, ok true, three revisions resolved, no diagnostics"
review: not-run
discoveries:
  - "Root resolution uses the physical script location, without Git or caller cwd; copied nested checkout with spaces and no Git metadata also passes."
  - "Existing shell convention is POSIX sh with set -eu; no shell lint recipe or configuration was found, and shellcheck is unavailable."
blockers: []
baseline: e66b4f588a9db0c0f72e5ed3f276bf458c68e93f
candidate_revision: 7ec8e4b3841282e9bf71107cb1c6fb480629a98f
tested_revision: 7ec8e4b3841282e9bf71107cb1c6fb480629a98f
---

Author: Implementer, worker `repo-root-impl`. Workspace `/tmp/brainlab repo-root impl`, branch `task/repo-root-command`. No merge, branch switch, main-checkout edits, push, publication or deployment. This report and the task log are evidence-only successors to the tested implementation commit; return their creating SHA after committing them.

## Changes

- [justfile](../../../justfile): documented `repo-root *args` forwards argument boundaries to the executable, matching existing recipes.
- [bin/repo-root](../../../bin/repo-root): mode `100755`, POSIX shell wrapper resolves its own parent and delegates with `exec sh`.
- [scripts/repo-root.sh](../../../scripts/repo-root.sh): mode `100644` like existing shell implementations; rejects any argument with `Usage: repo-root` on stderr and exit 1; otherwise prints its script-relative physical checkout root with one trailing newline. `CDPATH` is cleared during directory resolution to prevent extra output.
- [scripts/test-repo-root.py](../../../scripts/test-repo-root.py): three standard-library unittest tests cover bin/just from `/`, real worktree and copied space-containing checkout without Git metadata, argument rejection (one, multiple and empty arguments), and recipe discovery. Fixtures live in ignored `.agents/scratch/` and are automatically removed.
- [README.md](../../../README.md): command, resolution choice, no-argument contract and focused test invocation documented.
- [TASK_LOGS.md](../../TASK_LOGS.md#2026-10-04-repo-root-command): execution record appended. No application dependencies added; existing command implementations and prototype files are unchanged.

## Verification at the tested revision

All commands below ran from the assigned worktree unless another cwd is specified.

| Exact command | Exit and actual output |
| --- | --- |
| `python3 scripts/test-repo-root.py -v` | 0; `test_extra_arguments_fail_without_stdout`, `test_recipe_is_listed`, `test_root_from_unrelated_cwd_and_space_path` all `ok`; `Ran 3 tests in 0.089s`, `OK` |
| `just test-agent-routing` | 0; 13 dots; `Ran 13 tests in 4.859s`, `OK`; no network or real harness launch |
| `sh -n bin/repo-root scripts/repo-root.sh` | 0; empty stdout/stderr |
| `git diff --check e66b4f5..HEAD` | 0; empty output |
| `git diff --exit-code e66b4f5 HEAD -- poc-001-linked-formation assets shared tools .agents scripts/agent-routing.py scripts/doctor.sh scripts/export-token-pngs.py scripts/test-agent-routing.py bin/agent-routing bin/doctor bin/export-token-pngs bin/test-agent-routing` | 0; empty output, protected code and existing commands unchanged |
| `git ls-files --stage bin/repo-root scripts/repo-root.sh` | 0; modes `100755` and `100644` respectively |
| `git status --short`; `git branch --show-current`; `git rev-parse HEAD` | 0; clean status, `task/repo-root-command`, `7ec8e4b3841282e9bf71107cb1c6fb480629a98f` before evidence edits |

The following exact capture command executed the public CLI probes, printed JSON records, asserted the contracts, and exited 0:

```sh
python3 - <<'PY'
import json
from pathlib import Path
import subprocess
root = Path.cwd()
for command, cwd in ((['just', 'repo-root'], root),
                     ([str(root / 'bin/repo-root')], Path('/'))):
    for args in ([], ['extra'], ['two words', '--help']):
        result = subprocess.run(command + args, cwd=cwd, capture_output=True, text=True)
        print(json.dumps({'command': command + args, 'cwd': str(cwd),
                          'exit': result.returncode, 'stdout': result.stdout,
                          'stdout_lines': len(result.stdout.splitlines()),
                          'stderr': result.stderr}))
        if args:
            assert result.returncode != 0 and result.stdout == ''
            assert 'usage' in result.stderr.lower()
        else:
            assert result.returncode == 0 and result.stdout == str(root) + '\n'
            assert result.stderr == ''
PY
```

Actual records (stdout/stderr shown as JSON strings, preserving newlines):

| Command | cwd | Exit | stdout | Lines | stderr |
| --- | --- | --- | --- | --- | --- |
| `just repo-root` | worktree | 0 | `"/tmp/brainlab repo-root impl\n"` | 1 | `""` |
| `just repo-root extra` | worktree | 1 | `""` | 0 | `"Usage: repo-root\nerror: Recipe \u0060repo-root\u0060 failed on line 9 with exit code 1\n"` |
| `just repo-root 'two words' --help` | worktree | 1 | `""` | 0 | same as preceding row |
| `'/tmp/brainlab repo-root impl/bin/repo-root'` | `/` | 0 | `"/tmp/brainlab repo-root impl\n"` | 1 | `""` |
| `'/tmp/brainlab repo-root impl/bin/repo-root' extra` | `/` | 1 | `""` | 0 | `"Usage: repo-root\n"` |
| `'/tmp/brainlab repo-root impl/bin/repo-root' 'two words' --help` | `/` | 1 | `""` | 0 | `"Usage: repo-root\n"` |

`just --list` exited 0 with this complete stdout and empty stderr:

```text
Available recipes:
    agent-routing *args      # Resolve or launch a portable role with an explicit model route.
    default                  # List repository commands.
    doctor                   # Inspect development tools and Docker daemon access.
    export-tokens *args      # Export registered SVG tokens as PNGs (requires Python and CairoSVG).
    poc-001-build *args      # POC 001: build.
    poc-001-dev *args        # POC 001: dev.
    poc-001-install *args    # POC 001: install.
    poc-001-preview *args    # POC 001: preview.
    poc-001-test *args       # POC 001: test.
    poc-001-typecheck *args  # POC 001: typecheck.
    repo-root *args          # Print the absolute path of this checkout's root.
    test-agent-routing *args # Test routing and launch boundaries with stub executables.
```

## Environment and limits

Mechanical handoff validation ran with `/home/metatron/.bun/bin/bun .agents/skills/ruach-handoff/scripts/validate.ts docs/mailbox/repo-root-command/implementer.md --repo '/tmp/brainlab repo-root impl'`: exit 0, `schema_version: 1`, `ok: true`, `diagnostics: []`; baseline, candidate and tested revisions resolved to the SHAs above. This verifies structure and revision existence; it does not establish independent review or acceptance.

Initial sandboxed `git add` and `git commit` failed because linked worktree metadata lives under `/opt/dev/tehom-brainlab/.git/worktrees/brainlab-repo-root-impl`, outside the writable mount. Authorized escalation allowed only this assigned branch's commit. The initial sandboxed focused test failed all three test setups with `OSError: [Errno 30] Read-only file system` under `.agents/scratch/`; the same unchanged test then passed with filesystem escalation. That first test command was batched with successful syntax/whitespace commands, so the outer shell exited 0 despite the Python test failure; only the standalone successful rerun establishes the test result above.

Initial `bun install --frozen-lockfile` exited 127 (`bun: command not found`). `/home/metatron/.bun/bin/bun install --frozen-lockfile`, cwd `.agents/skills/ruach-handoff`, ran with filesystem escalation and exited 0: Bun 1.4.2, ajv 8.20.0, yaml 2.9.1, six packages installed in 27ms. Packages remain skill-local and ignored; package manifest and lockfile are unchanged. Application dependencies were not installed.

No established shell lint command/configuration was found; `shellcheck` is absent. Shell syntax was checked as recorded. Prototype suites/builds, shell symlink alias behavior, independent review and integration were not run; they are outside this assignment. No implementation blockers remain.
