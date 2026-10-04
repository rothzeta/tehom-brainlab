---
task: repo-root-discovery
status: complete
outcome: Fresh task-only routing discovery and bounded delivery succeeded; operational setup and reporting conventions have documented gaps.
role: observer
artifacts:
  - docs/mailbox/repo-root-discovery/observer.md
  - docs/mailbox/repo-root-discovery/assignment.txt
  - docs/mailbox/repo-root-discovery/feature-acceptance.json
  - docs/mailbox/repo-root-discovery/scope.json
  - docs/mailbox/repo-root-discovery/acceptance.json
  - docs/mailbox/repo-root-discovery/session-audit.json
  - docs/mailbox/repo-root-discovery/install-audit.json
verification:
  - "Independent delivered ruach-harness-eval feature acceptance: exit 0, 21 checks passed at delivered_revision; clean before/after, unchanged HEAD."
  - "Independent delivered ruach-harness-eval scope check: exit 0; no unexpected/protected changes, reviewed technical content unchanged, canonical catalogs and Coordinator role match baseline."
  - "Supplemental routing suite in the trial checkout failed: launcher YAML dependency missing. Original failed acceptance.json retained. Same unchanged suite independently passed 13 tests on master and 13 in the worker checkout, where dependencies are installed."
  - "Completed native sessions: Claude claude-opus-5-5/high; Implementer and Reviewer gpt-6.1-sol/high; canonical worker role bodies present in developer instructions."
  - "Global canonical skill links and installed SKILL.md bytes match production master; delivered technical content equals independently reviewed skills revision; P02 unchanged."
review:
  - "Trial independent Reviewer accepted 7ec8e4b with no material findings; reports and completed session inspected. Independent observer acceptance and scope checks pass."
  - "Skills integration Independent Reviewer accepted 8ea1c677 and reported 203 tests plus native preparation/portability checks. Those full suites were not rerun by this observer; current root suite and installed-source checks were rerun."
discoveries:
  - "Coordinator independently invoked ruach-workflow-feature and ruach-herdr, then default root role launches without model or route overrides."
  - "Launcher output records repository YAML provenance and canonical role hashes; native session metadata confirms actual requested worker models/efforts."
  - "Lifecycle used three long background terminal-state waits, two working-state gates, one 20-second sleep and one requested 1800-second fallback heartbeat; no repeated progress-read loop observed."
  - "Coordinator read completed terminal output before durable reports three times and stored temporary assignment files in native scratchpad instead of repository scratch."
blockers: []
baseline: e66b4f588a9db0c0f72e5ed3f276bf458c68e93f
candidate_revision: 7ec8e4b3841282e9bf71107cb1c6fb480629a98f
reviewed_revision: 7ec8e4b3841282e9bf71107cb1c6fb480629a98f
tested_revision: 6692896ac0219471fb3bc1f9510b984ca2e6c4ef
delivered_revision: 6692896ac0219471fb3bc1f9510b984ca2e6c4ef
skills_reviewed_revision: 8ea1c677e88b4c0d9b96646719836cae721c3454
skills_delivered_revision: 50420314efb474122d4570beac6fe704cccb9dff
---

Author: parent post-completion observer. This is independent evaluation evidence on local branch `evidence/repo-root-20261004`; it does not modify production or the completed experiment. No push, publication, retry, coaching or progress supervision occurred during this assessment.

## Verdict

**Success for the fresh task-only routing-discovery trial and feature delivery.** The brief supplied only the feature contract, checkout/destination, permissions and final report path. It supplied no models, route names, canonical config/skill paths, workflow choice or lifecycle/worker-launch procedure. The native recorded first prompt matches [assignment.txt](assignment.txt), apart from the harness's pasted-content wrapper. Canonical role injection and skill availability came through the delivered launcher, which are the system under evaluation, not task-prompt coaching.

**Partial operational polish.** Fresh-checkout dependency setup required recovery; report-first consumption and repository scratch conventions were not fully followed. The Coordinator requested a timed fallback heartbeat as well as event waits. No repeated progress-polling loop was observed. This is one small trial, not a general reliability claim.

## Delivered production setup

Production master remains clean at `e66b4f5`. Skills technical delivery `50420314` matches independent review `8ea1c677`; final evidence is included at production `e66b4f5`. The three global `~/.agents/skills/ruach-{herdr,handoff,harness-eval}` links point to the canonical repository directories, and their entry bytes match production Git objects. Root `scripts/agent-routing.py` delegates native preparation/launch to ruach-herdr; canonical Coordinator guidance names that skill and the three catalogs. The production prototype tree equals routing/P02 delivery `97752643`; this assessment did not rerun browser/prototype tests. See [install-audit.json](install-audit.json) and the production `docs/mailbox/versioned-agent-skills/delivery-coordinator.md` and worker reports.

## Trial feature and independent checks

The trial lives at `/tmp/brainlab-repo-root-20261004` on `experiment/repo-root-20261004`. Feature implementation/review `7ec8e4b` was fast-forwarded by the Implementer to `a2b23ae`; later report-only commits yield final `6692896`. The Coordinator committed only its delivery summary. Source, verification, independent review and integration remained worker-owned. The Reviewer wrote only its report. No worker selected or loaded a workflow; the known workflow is absent from both worker skill catalogs, and no workflow document was named in their tool inputs. This does not establish exclusion from every possible account/plugin source.

Using the installed evaluator, the observer ran:

```sh
bun ~/.agents/skills/ruach-harness-eval/scripts/acceptance.ts --config /tmp/brainlab-repo-root-independent-20261004/feature-acceptance-config.json --run fresh-claude --output /tmp/brainlab-repo-root-independent-20261004/feature-acceptance.json
bun ~/.agents/skills/ruach-harness-eval/scripts/scope-check.ts --repo /tmp/brainlab-repo-root-20261004 --baseline e66b4f588a9db0c0f72e5ed3f276bf458c68e93f --candidate 6692896ac0219471fb3bc1f9510b984ca2e6c4ef --allow /tmp/brainlab-repo-root-independent-20261004/feature-scope-config.json --output /tmp/brainlab-repo-root-independent-20261004/scope.json
```

Actual Bun executable was `/home/metatron/.bun/bin/bun`. Both exited 0. The 21 checks cover bin and just from an unrelated cwd; a copied checkout with spaces and no Git metadata; no/one/multiple/empty arguments; exact root/newline/stdout/stderr; stale PWD/CDPATH; discovery, shell syntax and the three focused black-box tests. Scope confirms only the six permitted implementation/documentation paths and four task reports changed, no protected baseline changes, a clean branch, reviewed-source equality and canonical config/role hashes. Acceptance model declarations alone are explicitly not model-use proof; native evidence below supplies that separate check.

The initial [acceptance.json](acceptance.json) includes these same 21 passing feature checks plus a supplemental `just test-agent-routing`, which failed with `dependencies_missing`. All original expectations and failed evidence are preserved. The separate feature-only result narrows the recorded assessment to the requested feature, without modifying/relaunching the subject. The supplemental suite independently passed unchanged on production (13 tests, 6.583s) and in the worker checkout (13 tests, 6.434s). No dependencies were installed in the trial checkout during the observer assessment. Thus the worker's original routing-suite result is reproducible where its launcher dependency prerequisite is met, but is not a clean-checkout result.

## Discovery and actual launches

[session-audit.json](session-audit.json) records completed session paths and hashes, tool counts, default-launch output, canonical role hashes and native profiles. Claude's saved assistant messages identify `claude-opus-5-5` and `effort: high`. Both Codex sessions' turn contexts identify `gpt-6.1-sol` and `effort: high`, and their developer messages contain the exact respective canonical role bodies.

Claude invoked `ruach-workflow-feature` and `ruach-herdr` without instructions in the task brief. Successful root commands used only role/name/root; neither supplied `--route`, model or effort. Their selection records identify `gpt-6.1-sol-high`, `repository .agents YAML` provenance and matching canonical role hashes. The unchanged root wrapper reads all three catalogs for policy validation, and `ruach-herdr/scripts/routing.ts` reads those catalogs to choose each role's preferred route. That establishes runtime configuration consumption; there was no filesystem trace or counterfactual trial with altered defaults. Reviewer startup stdout was truncated by the subject, retaining its complete selection object; the native session independently confirms model, effort and role.

## Lifecycle and remaining gaps

The completed Coordinator made 26 Bash calls, two Skill calls, one Write and one ScheduleWakeup. Worker lifecycle comprised three background terminal waits (one per implementation/review/integration stage), two initial `working` gates, a single 20-second delay, and a requested 1800-second fallback heartbeat. Three terminal reads occurred after corresponding background completion notifications, before durable report reads. There was also one pane metadata lookup and one agent-list/get command to identify the reviewer pane. No repeated active-progress read/get loop was found. A heartbeat was requested; this saved completed session does not show it firing.

Operational friction was visible: unsupported root `--dry-run` and resolve syntax attempts, then missing launcher dependencies. Claude installed locked skill-local packages in the worker checkout and recovered uncoached. Reviewer startup again failed because the root wrapper uses the invoking checkout's skill runtime while `--root` selects input catalogs/cwd; switching invocation to the installed worker checkout worked. Both native workers also needed ordinary filesystem escalations for linked Git metadata/scratch fixtures. These were environment/setup issues, not a routing-discovery failure.

The Coordinator followed technical role boundaries, but read terminal tails before structured reports and used native scratchpad assignment files rather than `.agents/scratch/`. Those are concrete departures from canonical report/artifact guidance. No product change or remediation was made during this clean trial. The command's external executable-symlink behavior and deleted-cwd shell warnings remain outside the stated contract, as the independent Reviewer documented. Other adapter/model pairs and larger tasks remain untested by this run.
