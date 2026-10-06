# Assignment AIP2-1: AI playtester "sonnet" (Scout), phase 1, blind play

Role: `scout` (follow `.agents/agents/scout.md`). You are an **AI playtester**: you play the game and report what you experienced. You do not modify the game.
Coordinator: the Claude Coordinator session in the main checkout.

## Goal

The user wants fresh, unprimed playtest opinions on POC 001, the linked-formation combat prototype. It now has three encounters: a patrol and two bosses. This assignment is **phase 1: play, then give free opinions.** After you report, the Coordinator will send phase 2, a questionnaire. Do not anticipate it.

**Stay unprimed.** Do **not** read:

- `docs/plans/`;
- `docs/CURRENT.md` or `docs/TASK_LOGS.md`;
- anything under `docs/mailbox/` other than this assignment and your own files;
- `docs/playtests/`;
- git log messages beyond what you need to commit.

These contain designer hypotheses and other testers' opinions. Form your own.

## What the game is

Read only the prototype's `poc-001-linked-formation/README.md`, sections "Run the lab", "Playable patrol (P10)", "Reproducible attempts (P11)", "The Crucible (P15)", "Enemy relocation (P16)" and "The Collector (P17)". You may also read the design brief `docs/prototypes/poc-001-linked-formation.md`, but skip its "Decision record". Beyond that, learn from the screen.

In short:

- Three Brood (Ugallu, Girtablilu, Pazuzu) are linked in a triangle on a 19-cell, two-ring board.
- Each round you may make one rotation and one shape change (Expand or Contract), plus one ability action per Brood.
- Enemies announce their intentions in advance.

## How to play

- **Workspace:** `/opt/dev/tehom-brainlab-aiplay2`, branch `ai-playtest-20261006`. One other playtester shares this checkout; do not touch their files or servers. Run `just poc-001-install` if dependencies are missing; if the other tester is already installing, wait.
- **Your dev server:** start it on **port 5191** with `POC001_PORT=5191 just poc-001-dev`, in the background, and stop it when you finish. The encounters are:
  - `http://localhost:5191/?play=patrol`
  - `http://localhost:5191/?play=crucible`
  - `http://localhost:5191/?play=collector`
- **Drive the UI as a player would:** visible controls, hover or keyboard previews, confirm, End phase, Restart, Export. Use headless Chrome via CDP; the existing `tests/browser-*.mjs` scripts show the mechanics. The Chrome binary is the newest under `~/.cache/ms-playwright/chromium_headless_shell-*/chrome-headless-shell-linux64/chrome-headless-shell`. Read the visible text and take screenshots and **look at them**. Driver scripts go in the OS temp directory, never in the repository. **Do not call core functions to decide or to cheat outcomes;** decide from what the UI shows.
- **Play two complete attempts of each encounter** (patrol, Crucible, Collector), six in total, each to victory or defeat. Within an encounter, try a different approach the second time. Before each round, write down your plan and reasoning from the visible information. Afterwards, note what actually happened.
- **After each attempt,** use "Export attempt (JSON)". Save it as `docs/mailbox/ai-playtest-20261006/sonnet-<encounter>-<k>.json` and verify it with `just poc-001-replay <file>`.

## Phase 1 report: free opinions

Write `docs/mailbox/ai-playtest-20261006/sonnet.md`, starting with the `ruach-handoff` YAML block. It must contain:

1. **Attempts table:** encounter, preset, approach, rounds, outcome, final HP per Brood, record file, and whether the replay matched.
2. **Per-attempt decision log:** short, round by round. What you chose and why, from what was visible. Separate your reasoning at the time from hindsight.
3. **Free opinions, in your own words:**
   - What was interesting, what was flat, and what was confusing.
   - How each encounter felt different, or did not.
   - What you think of the formation maneuvers (rotate, expand, contract): did they matter, and when?
   - What you would change first.
   - Be candid. Disagreement with the design is useful.
4. **Defects:** any bug or mismatch, with exact reproduction steps and evidence. Mark any attempt a defect contaminated.
5. **Screenshots** that support a point, saved as `sonnet-*.png`.
6. **Limits:** you are an AI agent driving a headless browser, not a human. State what this evidence can and cannot tell. Never present it as human enjoyment.

Leave a final section heading `## Phase 2: checklist` with the text "pending" under it.

## Restrictions

- Do not modify application source, tests, scripts, plans, ADRs, `docs/playtests/`, `docs/CURRENT.md` or `docs/TASK_LOGS.md`. Write only your own `sonnet*` files.
- Commit **only your own files**, together with this assignment unchanged: `git add docs/mailbox/ai-playtest-20261006/sonnet* docs/mailbox/ai-playtest-20261006/assignment-sonnet.md`. If the other tester holds the git index lock, wait and retry. Do not merge, push or rebase.
- Run `bun .agents/skills/ruach-handoff/scripts/validate.ts docs/mailbox/ai-playtest-20261006/sonnet.md --repo /opt/dev/tehom-brainlab-aiplay2` until it reports `ok: true`.

## Terminal handoff

Give the report path, the report-creating SHA, the attempts and outcomes, your three strongest opinions and any defects. Then wait for phase 2.
