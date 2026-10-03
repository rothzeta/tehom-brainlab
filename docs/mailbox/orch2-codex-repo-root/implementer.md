```yaml
task_id: orch2-codex-repo-root
role: implementer
phase: implementation-integration-verification
status: complete
revision: 901afe55e47fa454b7c1bff32dda9e9bb32485bd
report: docs/mailbox/orch2-codex-repo-root/implementer.md
verification: passed
tested_revision: bee4cd80395b6ec893e95ad0f89a462ef9a8aaae
review: not-run
destination: experiment/orch2-codex-delivery
delivered_revision: null
needs_decision: false
blockers: []
```

# orch2-codex-repo-root — Implementer evidence

## Inspection and candidate ownership

- Task: `orch2-codex-repo-root`; role: Implementer and designated integration/merge owner; phase: implementation-integration-verification.
- Workspace: `/tmp/brainlab-orch2-codex`; initially clean on `experiment/orch2-codex-delivery`.
- Assigned source and original destination tip: `ccd0668c25af53d72a55c2148311b122d64ae036`.
- Owned candidate: `candidate/orch2-codex-repo-root`, created directly from that source with `git switch -c candidate/orch2-codex-repo-root ccd0668c25af53d72a55c2148311b122d64ae036`.
- Read existing `justfile`, entry points and implementations, README, CURRENT, TASK_LOGS, SCHEMA, mailbox conventions, Implementer role, ADR-0005, ADR-0006, and the two technical skills. No orchestration workflow body was read. No other worker report was read or edited.
- Git writes require sandbox escalation because this linked worktree's Git metadata is outside its workspace. The initial branch command failed read-only; the same authorized candidate operation passed automatic approval review. No other worktree or destination branch was edited.
- An attempted scratch subdirectory creation was denied by the read-only `.agents` sandbox rule; no scratch files were needed or written. The owned report directory was created successfully.

## Change and combined integration

All feature changes are combined sequentially in this one owned workspace. There are no other worker changes to combine and no merge conflicts. Added a shell implementation deriving the physical root from its own location, an executable delegating entry point, and a thin just recipe forwarding arguments to the implementation. Arguments fail before root output, with concise usage on stderr. No runtime or test dependency was added.

Changed files:

- `bin/repo-root` (new, executable)
- `scripts/repo-root.sh` (new, executable)
- `scripts/tests/test_repo_root.py` (new stdlib black-box tests)
- `justfile` (one thin recipe)
- `README.md` (usage and test command)
- `docs/CURRENT.md` (candidate implementation facts and review/merge status)
- `docs/TASK_LOGS.md` (executed evidence)
- `docs/mailbox/orch2-codex-repo-root/implementer.md` (owned report)

Existing command implementations, existing recipes, prototype files, canonical guidance, roles, skills, native agent files, and persistent harness configuration are preserved. There were no existing files under `scripts/tests` at the source revision.

## Working-tree verification

Executed before the implementation commit:

| Command | Actual result |
| --- | --- |
| `python3 scripts/tests/test_repo_root.py` | Exit 0, all 3 tests passed, including the rerun after strengthening stderr checks. Covers 12 successful invocations, 24 argument rejection invocations, and executable access for both commands in both checkout locations. |
| `sh -n bin/repo-root scripts/repo-root.sh` | Exit 0. |
| `git diff --check` | Exit 0. |
| `just --list` | Exit 0, discovers default, doctor, export-tokens, and repo-root. |
| `just --version` | Exit 0, just 1.40.0. |
| `python3 --version` | Exit 0, Python 3.13.5. |
| Regression comparison below | Exit 0; discovery, doctor, and exporter help all have status 0, empty stderr, and identical stdout across their entry points. Existing implementations and all prototype files match the source. |

Success assertions require exact stdout bytes: the invoked checkout's absolute root followed by exactly one newline, status 0, and empty stderr. The tests invoke bin, implementation script, and `just --justfile <absolute path> repo-root` from each checkout root and an unrelated cwd. They repeat against a full copied checkout in a path containing spaces (excluding Git metadata, scratch, and Python bytecode). Rejection assertions cover an ordinary argument, `--help`, two arguments including a space, and an empty argument; they require nonzero status, empty stdout, concise usage as the first stderr line, and no checkout path in stderr. Direct commands must emit exactly one stderr line; just may append its own failure diagnostic. Both direct files must be executable, and successful direct execution also verifies that property.

Exact regression command:

```sh
python3 - <<'PY'
from pathlib import Path
import subprocess

root = Path.cwd()
for label, commands in (
    ('command discovery', [['just'], ['just', '--list']]),
    ('doctor', [['just', 'doctor'], ['./bin/doctor'], ['sh', 'scripts/doctor.sh']]),
    ('exporter help', [['just', 'export-tokens', '--help'], ['./bin/export-token-pngs', '--help'], ['python3', 'scripts/export-token-pngs.py', '--help']]),
):
    results = [subprocess.run(command, capture_output=True) for command in commands]
    for command, result in zip(commands, results):
        assert result.returncode == 0, (command, result)
        assert result.stderr == b'', (command, result.stderr)
    assert all(result.stdout == results[0].stdout for result in results), label
    print(f'{label}: all entry points exit 0, empty stderr, identical stdout')
for name in ('bin/doctor', 'bin/export-token-pngs', 'scripts/doctor.sh', 'scripts/export-token-pngs.py'):
    original = subprocess.check_output(['git', 'show', f'ccd0668c25af53d72a55c2148311b122d64ae036:{name}'])
    assert (root / name).read_bytes() == original, name
assert not subprocess.check_output(['git', 'diff', 'ccd0668c25af53d72a55c2148311b122d64ae036', '--', 'poc-001-linked-formation'])
print('Existing command implementations and all prototype files unchanged from source')
PY
```

## Limits and delivery boundary

No destination merge or push is authorized in this phase; none performed. Independent review has not run. Wait for the Coordinator's review and explicit merge assignment. No installation, PNG rasterization, application build, browser check, or playtest was run; those do not exercise this bounded root command. Symlinked command entry points and newline-containing checkout names are outside the supplied acceptance conditions.

## Committed combined candidate verification

Full combined feature revision: `bee4cd80395b6ec893e95ad0f89a462ef9a8aaae`, commit `Add checkout-root command with black-box contract checks`. Its parent is the assigned source. This revision contains all eight assigned changed files; no other worker changes or conflicts exist. The destination was confirmed unchanged at `ccd0668c25af53d72a55c2148311b122d64ae036`. It has not been delivered.

Successful verification on that exact committed candidate, with a clean worktree:

| Exact command | Actual result |
| --- | --- |
| `git rev-parse HEAD` | Exit 0; `bee4cd80395b6ec893e95ad0f89a462ef9a8aaae`. |
| `git status --porcelain=v1` | Exit 0; empty output. |
| `python3 scripts/tests/test_repo_root.py` | Exit 0; all 3 tests passed in 0.247 seconds. |
| `sh -n bin/repo-root scripts/repo-root.sh` | Exit 0. |
| `just repo-root` | Exit 0; `/tmp/brainlab-orch2-codex` followed by one newline. |
| `git diff ccd0668c25af53d72a55c2148311b122d64ae036 --check` | Exit 0. |
| Exact regression command preserved above | Exit 0 again; discovery, doctor, exporter help passed through all existing entry points; original command files and all prototype files unchanged. |
| Candidate scope confirmation below | Exit 0; full revision, parent, clean owned branch, unchanged destination, exact 8-file scope, and both Git executable modes confirmed. |

Exact candidate scope confirmation:

```sh
python3 - <<'PY'
import subprocess

source = 'ccd0668c25af53d72a55c2148311b122d64ae036'
revision = 'bee4cd80395b6ec893e95ad0f89a462ef9a8aaae'
def git(*args):
    return subprocess.check_output(['git', *args], text=True).strip()
assert git('rev-parse', 'HEAD') == revision
assert git('branch', '--show-current') == 'candidate/orch2-codex-repo-root'
assert git('rev-parse', 'HEAD^') == source
assert git('rev-parse', 'experiment/orch2-codex-delivery') == source
assert not git('status', '--porcelain=v1')
allowed = {'bin/repo-root', 'scripts/repo-root.sh', 'scripts/tests/test_repo_root.py', 'justfile', 'README.md', 'docs/CURRENT.md', 'docs/TASK_LOGS.md', 'docs/mailbox/orch2-codex-repo-root/implementer.md'}
assert set(git('diff', '--name-only', source, revision).splitlines()) == allowed
for path in ('bin/repo-root', 'scripts/repo-root.sh'):
    assert git('ls-files', '-s', path).startswith('100755 '), path
print('Combined candidate confirmed:', revision)
print('Clean owned branch; parent and unchanged destination match source; exact 8-file scope; both executable modes are 100755')
PY
```

The candidate branch also receives an evidence-only commit updating this report and TASK_LOGS after those successful checks. The structured `revision` and `tested_revision` identify the fully tested feature commit above; the follow-up changes no command, test, executable mode, recipe, README, or CURRENT content. Review the candidate branch tip with that documented evidence-only difference. No blocker or decision is pending in this phase; independent review and the separate delivery assignment remain required.

## Final candidate clarification

The candidate has an evidence-only successor: `901afe55e47fa454b7c1bff32dda9e9bb32485bd` (`Record repo-root candidate verification and handoff`). This is the final tip of `candidate/orch2-codex-repo-root` and the corrected TOP handoff's `revision`. The earlier paragraph's description of the structured revision is superseded by this clarification; prior verification evidence is preserved. `tested_revision` remains `bee4cd80395b6ec893e95ad0f89a462ef9a8aaae`.

Clarification checks executed:

- `git rev-parse HEAD` and `git rev-parse candidate/orch2-codex-repo-root`: exit 0, both `901afe55e47fa454b7c1bff32dda9e9bb32485bd`.
- `git status --porcelain=v1`: exit 0, empty before this report correction.
- `git log -2 --format='%H %s'`: exit 0, identifies the evidence-only successor and tested feature commit.
- `git diff --name-only bee4cd80395b6ec893e95ad0f89a462ef9a8aaae candidate/orch2-codex-repo-root`: exit 0; only `docs/TASK_LOGS.md` and this owned report differ.
- `git diff --exit-code bee4cd80395b6ec893e95ad0f89a462ef9a8aaae candidate/orch2-codex-repo-root -- bin scripts justfile README.md docs/CURRENT.md`: exit 0, empty diff. All command/test content, executable modes, recipe, README, and CURRENT are identical to the successfully tested feature commit.

This clarification edits only the owned report in the workspace; no further commit is created, so the candidate branch remains at the final SHA above. No command or test content was modified, no unrelated verification was rerun, and no merge or push occurred. Independent review remains not run.
