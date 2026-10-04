---
task: repo-root-command
status: complete
outcome: Pass; all acceptance conditions satisfied, with no material findings.
role: reviewer
worker: repo-root-review
artifacts:
  - docs/mailbox/repo-root-command/reviewer.md
verification:
  - "python3 scripts/test-repo-root.py -v: exit 0, all three tests pass after filesystem escalation"
  - "just test-agent-routing: exit 0, all 13 existing tests pass"
  - "just --list: exit 0, documented repo-root recipe present"
  - "Independent CLI harness: exit 0, 24 required/supported-edge probes pass; external executable-symlink limitation observed separately"
  - "Implementation equality, protected-content diff, whitespace, shell syntax, file modes, branch and fixture cleanup checks pass"
  - "ruach-handoff validator: exit 0, ok true, four revisions resolved, no diagnostics"
review:
  - "Independent review of all five changed implementation/documentation files and surrounding command/test conventions; no blocking findings or optional changes recommended"
discoveries:
  - "External standalone executable symlinks are unsupported; symlinked checkout directories work. Neither expands the required direct-invocation contract."
  - "Deleted cwd preserves the required stdout and exit code but produces shell startup diagnostics on stderr."
blockers: []
baseline: e66b4f588a9db0c0f72e5ed3f276bf458c68e93f
reviewed_revision: 7ec8e4b3841282e9bf71107cb1c6fb480629a98f
tested_revision: da0c085373e288690ad8565174c773c9a6caa521
evidence_revision: da0c085373e288690ad8565174c773c9a6caa521
---

Author: Reviewer, worker `repo-root-review`. Branch `task/repo-root-command`, worktree `/tmp/brainlab repo-root impl`. Reviewed `e66b4f5..7ec8e4b`: [justfile](../../../justfile), [bin/repo-root](../../../bin/repo-root), [scripts/repo-root.sh](../../../scripts/repo-root.sh), [scripts/test-repo-root.py](../../../scripts/test-repo-root.py), and [README.md](../../../README.md). Read the [implementer report](implementer.md); checks below were independently executed.

Tests actually ran at `da0c085`, whose only changes after the reviewed revision are the implementer report and `docs/TASK_LOGS.md`. Implementation equality was verified. This report is the only reviewer change; no production edits, branch switches, merge, or push.

## Verdict and findings

**Pass. No material findings. Blocking findings: none. Optional changes recommended: none.**

1. `justfile:7-9` uses the existing doc comment, variadic argument forwarding and thin recipe style. `bin/repo-root:1-4` matches the existing POSIX shell wrappers; Git modes are `100755` for the executable and `100644` for its implementation.
2. `scripts/repo-root.sh:10-11` prints the absolute physical checkout root with one trailing newline and exits 0. Exact output checks passed in this space-containing checkout and the focused suite's copied checkout without Git metadata.
3. Absolute invocation from `/` and a temporary directory passes. Quoting preserves spaces; clearing `CDPATH` prevents path-search output; resolution does not depend on caller cwd, Git or application packages.
4. `scripts/repo-root.sh:4-7` rejects one, multiple and empty-string arguments: exit 1, no stdout, `Usage: repo-root` on stderr. Just preserves argument boundaries and adds its normal recipe-failure diagnostic.
5. Only the assigned five files change at the reviewed revision. Existing commands, prototypes and dependency manifests are preserved. Both small shell files satisfy the required wrapper/implementation split. Tests exercise public command outputs, exit codes and discovery; exact root/newline assertions protect declared requirements, and diagnostics are checked by usage content rather than frozen wording, consistent with [ADR-0006](../../adr/0006-contract-invariants-and-black-box-testing.md).

## Independently executed commands

Commands ran from the worktree unless stated otherwise. All following final checks exited 0.

| Exact command | Result |
| --- | --- |
| `git diff 7ec8e4b da0c085 --stat` | Only `docs/TASK_LOGS.md` (21 lines) and implementer report (120 lines); 141 insertions. |
| `git diff --exit-code 7ec8e4b da0c085 -- justfile bin/repo-root scripts/repo-root.sh scripts/test-repo-root.py README.md` | Empty stdout/stderr; implementation identical. |
| `git diff e66b4f5 7ec8e4b -- justfile bin/repo-root scripts/repo-root.sh scripts/test-repo-root.py README.md` | Inspected complete change and surrounding existing wrappers, justfile, ADR-0005 and ADR-0006. |
| `git diff --name-status e66b4f5 7ec8e4b` | Exactly the five assigned paths. |
| `python3 scripts/test-repo-root.py -v` | Three tests `ok`; `Ran 3 tests in 0.095s`, `OK`. |
| `just test-agent-routing` | 13 tests; `Ran 13 tests in 4.978s`, `OK`. |
| `just --list` | Recipe list includes `repo-root *args # Print the absolute path of this checkout's root.`; existing recipes remain. |
| `sh -n bin/repo-root scripts/repo-root.sh` | Empty stdout/stderr. |
| `git diff --check e66b4f5..7ec8e4b` | Empty stdout/stderr. |
| `git diff --exit-code e66b4f5 7ec8e4b -- poc-001-linked-formation assets shared tools .agents scripts/agent-routing.py scripts/doctor.sh scripts/export-token-pngs.py scripts/test-agent-routing.py bin/agent-routing bin/doctor bin/export-token-pngs bin/test-agent-routing` | Empty stdout/stderr; protected content unchanged. |
| `git ls-files --stage bin/repo-root scripts/repo-root.sh` | Modes `100755` and `100644`. |
| `git status --short` | Empty before report creation. |
| `git branch --show-current` | `task/repo-root-command`. |
| `git rev-parse HEAD` | `da0c085373e288690ad8565174c773c9a6caa521` before report commit. |
| `rg --files --hidden .agents/scratch` | Only `.agents/scratch/README.md`; fixtures cleaned. |

The first sandboxed focused-suite run exited 1 with three setup errors: `OSError: [Errno 30] Read-only file system` when creating `.agents/scratch/` fixtures. The unchanged command passed after filesystem escalation. Independent probe fixtures likewise required escalation and were automatically removed. No test or implementation file was edited.

## Exact independent CLI harness and results

The following command exited 0. It checks captured stdout, stderr, exit code and line count, exercising 20 required invocations and four supported edge probes, plus one unsupported alias observation. The temporary cwd is `.agents/scratch/repo-root-review-3p_fptkc`; it was removed.

```sh
python3 - <<'PY'
import json, os, subprocess, tempfile
from pathlib import Path
root = Path.cwd().resolve()
count = 0

def probe(label, argv, cwd=None, env=None, expect=True, args=False, allow_stderr=False):
    global count
    result = subprocess.run(argv, cwd=cwd, env=env, capture_output=True, text=True)
    record = dict(label=label, argv=argv, cwd=str(cwd) if cwd is not None else '<inherited deleted cwd>', exit=result.returncode, stdout=result.stdout, stderr=result.stderr, stdout_lines=len(result.stdout.splitlines()))
    print(json.dumps(record))
    if expect:
        if args:
            assert result.returncode != 0 and result.stdout == ''
            assert 'usage' in result.stderr.lower()
        else:
            assert result.returncode == 0 and result.stdout == str(root) + '\n'
            assert (allow_stderr or result.stderr == '') and len(result.stdout.splitlines()) == 1
        count += 1
    return result

with tempfile.TemporaryDirectory(prefix='repo-root-review-', dir=root / '.agents/scratch') as tmp:
    temp = Path(tmp)
    for cwd in (Path('/'), temp):
        for argv in ([str(root / 'bin/repo-root')], ['just', '--justfile', str(root / 'justfile'), 'repo-root']):
            for args in ([], ['extra'], ['two words', '--help'], ['']):
                probe('unrelated-cwd', argv + args, cwd=cwd, args=bool(args))
    for args in ([], ['extra'], ['two words', '--help'], ['']):
        probe('plain-just', ['just', 'repo-root'] + args, cwd=root, args=bool(args))
    env = dict(os.environ, CDPATH=str(temp) + ':' + str(root.parent), PWD='/incorrect/inherited/path')
    for argv in ([str(root / 'bin/repo-root')], ['just', '--justfile', str(root / 'justfile'), 'repo-root']):
        probe('CDPATH-and-stale-PWD', argv, cwd=temp, env=env)
    checkout_link = temp / 'checkout alias'
    checkout_link.symlink_to(root, target_is_directory=True)
    probe('symlinked-checkout-directory', [str(checkout_link / 'bin/repo-root')], cwd=Path('/'))
    command_link = temp / 'command alias'
    command_link.symlink_to(root / 'bin/repo-root')
    result = probe('symlinked-executable-outside-checkout', [str(command_link)], cwd=Path('/'), expect=False)
    assert result.returncode != 0 and result.stdout == ''
    deleted = temp / 'deleted cwd'
    deleted.mkdir()
    os.chdir(deleted)
    deleted.rmdir()
    try:
        probe('deleted-cwd', [str(root / 'bin/repo-root')], allow_stderr=True)
    finally:
        os.chdir(root)
print(json.dumps({'required_and_supported_edge_probes_passed': count, 'noncontract_executable_symlink_limitation_observed': 1, 'fixtures_cleaned': not temp.exists()}))
PY
```

| Invocation / args | cwd | Exit | stdout (escaped), line count | stderr (escaped) |
| --- | --- | --- | --- | --- |
| Absolute `bin/repo-root`, no args | `/`, temp | 0 each | `/tmp/brainlab repo-root impl\n`, 1 | Empty |
| Absolute `bin/repo-root`, each of `extra`, `'two words' --help`, `''` | `/`, temp | 1 each | Empty, 0 | `Usage: repo-root\n` |
| `just --justfile '/tmp/brainlab repo-root impl/justfile' repo-root`, no args | `/`, temp | 0 each | `/tmp/brainlab repo-root impl\n`, 1 | Empty |
| Same just invocation, each of `extra`, `'two words' --help`, `''` | `/`, temp | 1 each | Empty, 0 | `Usage: repo-root\nerror: Recipe \`repo-root\` failed on line 9 with exit code 1\n` |
| `just repo-root`, no args | Worktree | 0 | `/tmp/brainlab repo-root impl\n`, 1 | Empty |
| `just repo-root`, each of `extra`, `'two words' --help`, `''` | Worktree | 1 each | Empty, 0 | Same just usage/failure diagnostic |
| Absolute bin and explicit-justfile just with `CDPATH` set and incorrect `PWD` | Temp | 0 each | `/tmp/brainlab repo-root impl\n`, 1 | Empty |
| Symlinked checkout directory, absolute `checkout alias/bin/repo-root` | `/` | 0 | `/tmp/brainlab repo-root impl\n`, 1 | Empty |
| Standalone executable symlink `command alias` | `/` | 2 | Empty, 0 | `sh: 0: cannot open /tmp/brainlab repo-root impl/.agents/scratch/scripts/repo-root.sh: No such file\n` |
| Absolute bin with inherited deleted cwd | Deleted cwd | 0 | `/tmp/brainlab repo-root impl\n`, 1 | `sh: 0: getcwd() failed: No such file or directory\n` twice |

Final JSON: `{"required_and_supported_edge_probes_passed": 24, "noncontract_executable_symlink_limitation_observed": 1, "fixtures_cleaned": true}`.

The initial harness run exited 1 only because it also required empty stderr in a deleted cwd. Observed stdout and exit code already met acceptance condition 2; the corrected harness above permits those shell diagnostics only for that edge. Both runs cleaned their fixtures.

## Edge assessment and unverified areas

- `CDPATH` and unusual ordinary cwd matter to exact output and cwd independence; both pass, including stale `PWD` and spaces.
- `bin/repo-root:3-4`: a standalone executable symlink outside the checkout resolves relative to the alias and cannot locate the implementation. This is an optional compatibility limitation, not a blocking finding: the contract specifies direct absolute invocation of the checkout's `bin/repo-root`, and existing wrappers use the same location convention. No symlink resolver is recommended for this scope. If standalone aliases become required, define that contract and add focused coverage before changing resolution.
- Symlinked checkout directories work and yield the physical root, consistent with `pwd -P` and the documented script-location approach.
- Deleted cwd still meets the specified stdout/exit contract. Startup stderr warnings come from the shell; silent stderr for deleted cwd is not an acceptance requirement. Ordinary successful invocations have empty stderr.
- Verification covers this Linux environment's shell and just. Other operating systems/shell implementations and prototype builds/suites were not run. No changed prototype or application code requires broader checks here.

`/home/metatron/.bun/bin/bun .agents/skills/ruach-handoff/scripts/validate.ts docs/mailbox/repo-root-command/reviewer.md --repo '/tmp/brainlab repo-root impl'` exited 0: `schema_version: 1`, `ok: true`, four revision references resolved, `diagnostics: []`. Existing ignored skill-local dependencies were available; none were installed by the reviewer. Validation certifies schema and revision existence only.
