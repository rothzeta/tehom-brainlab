task: AIP2-1-sonnet-phase-1
role: scout (AI playtester "sonnet")
status: complete
outcome: Six attempts played to the end (patrol x2, Crucible x2, Collector x2), all victories; every record replays; no confirmed defect, one cosmetic UI mismatch and several candid design opinions.
tested_revision: c82ec3c71a499760fc2bf7c40c9b162a6856d03b
artifacts:
  - docs/mailbox/ai-playtest-20261006/sonnet.md
  - docs/mailbox/ai-playtest-20261006/sonnet-patrol-1.json
  - docs/mailbox/ai-playtest-20261006/sonnet-patrol-2.json
  - docs/mailbox/ai-playtest-20261006/sonnet-crucible-1.json
  - docs/mailbox/ai-playtest-20261006/sonnet-crucible-2.json
  - docs/mailbox/ai-playtest-20261006/sonnet-collector-1.json
  - docs/mailbox/ai-playtest-20261006/sonnet-collector-2.json
  - docs/mailbox/ai-playtest-20261006/sonnet-patrol-preview-claw-protection.png
  - docs/mailbox/ai-playtest-20261006/sonnet-crucible-phase2-announced.png
  - docs/mailbox/ai-playtest-20261006/sonnet-collector-start.png
  - docs/mailbox/ai-playtest-20261006/sonnet-stale-selection.png
verification:
  - "just poc-001-replay on all six sonnet-*.json records: ok true for each (commands/events 11/47, 16/71, 25/97, 34/144, 12/50, 21/79)."
  - "Each commit/confirm was made through the visible UI controls (headless Chrome via CDP, mouse clicks and focus previews); no core functions were called to decide or alter outcomes."
  - "Forecast check: the 'If end phase now' HP lines I wrote down before ending the phase matched the HP after the enemy phase in every round I compared (all rounds with damage in the six attempts)."
  - "Validator: bun .agents/skills/ruach-handoff/scripts/validate.ts on this report; result recorded in the terminal handoff."
  - "Not run: the repository test suites and the browser runner (outside this assignment)."
review: not-run
discoveries:
  - "All six attempts ended in victory. The Expand then Impale 6 + Claw 4 + Gale 3 burst (13 damage a round) was never answered by any enemy."
  - "No defect found that contaminated an attempt. Cosmetic: the 'Selected:' line keeps a spent selection after Confirm (see Defects)."
  - "Design hazard: Shelter needs a Close ally, so Expand after planning a Shelter silently makes it illegal; the maneuver preview does not say so. It cost Girtablilu in crucible-2 (my error, not a defect)."
blockers: []

# AIP2-1 sonnet: phase 1 blind-play report

I played from the README sections and design brief you named and from the screen. I did not read plans, CURRENT, TASK_LOGS, other mailbox files or playtests. Build under test: branch `ai-playtest-20261006` at `c82ec3c` (prototype tree clean; dev server on port 5191 via `POC001_PORT=5191 just poc-001-dev`, stopped afterwards). Driver scripts lived in my session scratch, not in the repository.

One disclosure about method: before choosing the patrol-2 preset I opened "Wounded Ugallu" and read its previews (spending nothing), then switched to "Wounded Girtablilu" for the actual attempt. Previews, selections and hovering never spend actions, so no recorded attempt contains this.

## 1. Attempts table

| # | Encounter | Preset | Approach | Rounds | Outcome | Final HP (Ugallu / Girtablilu / Pazuzu) | Record | Replay |
|---|---|---|---|---|---|---|---|---|
| 1 | patrol | healthy | Expand on turn 1, Impale + Claw burst; kill Censer, then Harrier, then Warder | 3 | Victory | 5/18, 14/14, 14/14 | `sonnet-patrol-1.json` | ok: 11 commands, 47 events |
| 2 | patrol | wounded-girtablilu | Compact hold; Shelter her twice; kill Censer then Harrier; Expand only to finish the Warder | 4 | Victory | 6/18, 1/14, 11/14 | `sonnet-patrol-2.json` | ok: 16 commands, 71 events |
| 3 | Crucible | phase-one | Shape-dodge: Expand/Contract and rotation to step out of every fixed area, burst the boss | 6 | Victory | 4/18, 12/14, 12/14 | `sonnet-crucible-1.json` | ok: 25 commands, 97 events |
| 4 | Crucible | phase-one | Compact hold (no Expand until forced), Shelter every round, soak pulses | 9 | Victory | 5/18, fallen, fallen | `sonnet-crucible-2.json` | ok: 34 commands, 144 events |
| 5 | Collector | healthy | Boss rush; Expand then Impale + Claw + Gale; ignore both adds | 3 | Victory (Warder and Censer untouched at 10/10) | 14/18, 11/14, 11/14 | `sonnet-collector-1.json` | ok: 12 commands, 50 events |
| 6 | Collector | wounded-ugallu | Adds first (Warder, then Censer), then the boss; Crosswind once, rotations otherwise | 5 | Victory | 7/18, 11/14, 14/14 | `sonnet-collector-2.json` | ok: 21 commands, 79 events |

All six replays printed `{"ok":true,...,"phase":"victory"}`.

## 2. Per-attempt decision log

"Plan" is what I wrote before acting, from visible information (intentions list, link line, protection line, ability rule text, hover/focus previews and the "If end phase now" forecast). "Actual" is what the UI then showed. "Hindsight" is separate.

### patrol-1 (healthy)

- **R1 plan.** The no-action forecast read Ugallu 18 to 8. Claw into the Censer only did 2 because Ugallu stood in the Warder's front ("protection -2"); Impale was listed as illegal in Compact. Expand preview: Ugallu leaves the Warder's front, the Censer's splash shrinks to Girtablilu only, and Impale (6) becomes legal. Impale 6 + Claw 4 equals the Censer's 10 HP exactly; Gale (3, bypasses protection) goes to the Harrier.
  **Actual.** As planned. The Censer fell, the Harrier took 3 (13 to 10). In the enemy phase the Warder hit Ugallu for 3 and the Harrier for 7 (18 to 8), as forecast.
  **Hindsight.** The Harrier's 7 against its normal 4 is the isolation bonus from Spread; the forecast had already shown the total.
- **R2 plan.** Forecast with no action: Ugallu dead (Warder 3 + Harrier 7 against 8 HP). Kill the Harrier (10 HP) with Impale 6 + Claw 4 and use Gale on the Warder (12 to 9).
  **Actual.** As planned. Ugallu ended on 5.
- **R3 plan.** Warder 9 HP, nothing to protect: Impale 6 + Claw 4 = 10. **Actual.** Victory in round 3. Pazuzu skipped the last round.
- **Hindsight.** One maneuver (Expand) and two abilities did all the work. Rotation, Contract, Shelter and Crosswind were not needed.

### patrol-2 (wounded Girtablilu, 5/14)

- **R1 plan.** Harrier (4) and Censer splash (3) both target Girtablilu, so she dies without help; the forecast agreed. With Shelter on her she ends at 1. Plan: Ugallu Shelter on Girtablilu, Girtablilu Sting the Censer (4), Pazuzu Gale the Censer (3), stay Compact (keeps the Harrier at its base damage). Hypothesis: the Censer dies next round.
  **Actual.** Censer 10 to 3. The Shelter absorbed the 3-point splash (leaving 1 wasted) and the Harrier's 4 took her to 1.
- **R2 plan.** She is on 1 HP; the Censer is down to 3 and re-marks Pazuzu. Gale (bypass) kills the Censer exactly, Shelter again so the Harrier's 4 is absorbed, Sting on the Harrier (13 to 9). **Actual.** As planned; Ugallu 9, Girtablilu 1.
- **R3 plan.** Harrier on 9: Claw 4 + Sting 4 + Gale 3 = 11 kills it, leaving only the Warder's 3. **Actual.** Dead; the last Gale overkilled by 2.
- **R4 plan.** The Warder has 12 and Compact maximum is 11 (4+4+3), so Expand for Impale: 6 + 4 + 3 = 13. **Actual.** Victory in round 4.
- **Hindsight.** The Compact hold was only comfortable because nobody was isolated. Shelter was the decisive card twice. Her 1 HP finish was thin but fully visible in the forecast.

### crucible-1 (phase-one, shape-dodge)

- **R1 plan.** The A beat is an inner-ring pulse on ring 1 hitting all three Compact Brood, plus a mark on Ugallu. The no-action forecast read Ugallu 10, Girtablilu 9, Pazuzu 9. The Expand preview showed the pulse as "resolved" (hits nobody) with Ugallu on 15. Expand, then Impale, Claw, Gale. **Actual.** Boss 60 to 49. Claw did only 2 because Ugallu stood in the boss's front.
- **R2 plan (B beat).** The facing sector read "resolved" in Spread. Both rotations moved a Brood into the 3-cell sector (forecast Ugallu 7 or Girtablilu 9), so I did not rotate. **Actual.** Boss 38; only the mark landed.
- **R3 plan.** A beat again (misses in Spread). Burst takes the boss to 27, below the threshold, so Phase 2 would be announced next. **Actual.** 38 to 27; Ugallu 9.
- **R4 plan.** Phase 2A is an outer-ring pulse, which includes the Spread corners (forecast Ugallu 2 if I stayed). Contract put the pulse at "resolved"; Impale is illegal in Compact so Sting 2 (Girtablilu in front) + Claw 4 + Gale 3. **Actual.** Boss 18; splash left Ugallu 7.
- **R5 plan.** 2B sectors would hit Girtablilu and Pazuzu in Compact. Both rotations dodged; anticlockwise also moved the boss's protection onto Pazuzu (Gale bypasses protection), so Sting and Claw both did 4. **Actual.** Boss 7; Ugallu 4.
- **R6 plan.** Claw 4 + Sting 4 kills before the enemy phase. **Actual.** Victory in round 6.
- **Hindsight.** Every round I picked the maneuver whose preview said "resolved". Only the mark (3 a round on Ugallu, 2 in Phase 2 splash) ever hit.

### crucible-2 (phase-one, Compact hold)

- **R1 plan.** Stay Compact: Ugallu Shelter on himself against the 5-point pulse, Sting 4, Gale 3. **Actual.** Boss 53; Ugallu 14, Girtablilu 9, Pazuzu 9 (pulse 5 each, Shelter took 4 off Ugallu's).
- **R2 plan.** Sector hits nobody in Compact, the mark switched to Girtablilu (lowest HP fraction); I chose damage over Shelter. **Actual.** Claw 4, Sting 2 (she was in front), Gale 3; boss 44; she dropped to 6.
- **R3 plan.** A beat: pulse 5 + mark 3 would kill her (6 HP) unless she is Sheltered. Shelter her, rotate clockwise so Ugallu takes the protection and her Sting is a full 4. **Actual.** Boss 37; Ugallu 9, Girtablilu 2, Pazuzu 4.
- **R4 plan.** The mark again targets her; Shelter again; Sting 2 + Gale 3. **Actual.** Boss 32; nothing damaged me.
- **R5 plan.** Pulse kills Pazuzu (4) and Girtablilu (2) on ring 1, so Expand is forced; Shelter her against the mark; Impale and Gale.
  **Actual, and my mistake.** After Expanding I clicked Shelter on Girtablilu, but the targets were disabled (`illegal-target`: Shelter needs a Close ally and Expand made every link Stretched). My driver clicked a disabled button without my noticing, so I did not see the problem until the forecast read Girtablilu 0/14. I should have Sheltered before Expanding. Ugallu Claw instead; Boss 21. Girtablilu fell.
- **R6 plan.** Phase 2A: Contract (pulse "resolved"), Claw 4 + Gale 3. **Actual.** Boss 14; splash left Ugallu 7, Pazuzu 2.
- **R7 plan.** Pazuzu has 2 HP against sector + mark; rotate clockwise to dodge the sector and Shelter Pazuzu (preview said "eligible" this time). Gale. **Actual.** Boss 11; nothing landed.
- **R8 plan.** A splash would kill Pazuzu; I raced instead: Claw 4 + Gale 3 leaves the boss on 4, and one Claw next round finishes before the enemy phase. **Actual.** Pazuzu fell, Ugallu 5.
- **R9.** Claw killed the boss: Victory in round 9 with only Ugallu alive.
- **Hindsight.** The hold was fine against Phase 2 outer pulses (ring 1 is safe) and costly against Phase 1 inner pulses. The attempt was won on tempo, not on formation.

### collector-1 (healthy, boss rush)

- **R1 plan.** The sweep covers Ugallu and Girtablilu in Compact; Expand makes it "resolved" and the splash only hits Girtablilu. The Warder is out of support range (3/2), so the Collector is unprotected. Expand, Impale 6 + Claw 4 + Gale 3. **Actual.** 36 to 23; Ugallu 16, Girtablilu 11.
- **R2 plan.** The Collector moved to (-1,2) and sweeps Girtablilu's tile; both rotations dodge. Anticlockwise also put Pazuzu in the Warder's front (Gale ignores it). **Actual.** 23 to 10; I took only 2 + 3 damage.
- **R3 plan.** The Collector moved out of range again; Impale 6 + Claw 4 = 10. **Actual.** Victory in round 3 with both adds at full health.
- **Hindsight.** The adds, the ward range readout and the relocation never mattered.

### collector-2 (wounded Ugallu, 7/18, adds first)

- **R1 plan.** Every Compact maneuver preview showed Ugallu dead; only Expand left him on 5. So the intended Compact hold was not available. Switched to "adds first": Expand, Impale + Claw kill the Warder (10), Gale on the Censer. **Actual.** Warder dead; Censer 7; Girtablilu took 3; Ugallu stayed on 7.
- **R2 plan.** Rotate clockwise to dodge the sweep, Claw + Gale kill the Censer exactly, Impale the Collector (36 to 30). **Actual.** As planned; the Collector moved to a slot with no ward.
- **R3 plan.** Collector alone: I used Crosswind (clockwise) instead of a free rotation to see it work; Impale + Claw. **Actual.** 30 to 20; the preview showed the sweep cells shifting to "resolved".
- **R4 plan.** Rotate (dodge), burst 13. **Actual.** 20 to 7.
- **R5 plan.** Claw 4 + Gale 3 kills first. **Actual.** Victory in round 5.
- **Hindsight.** After the Warder died the only enemy damage source was one sweep I dodged every round. Ugallu took no damage after round 1.

## 3. Free opinions

### What was interesting

- **Reading the preview as a puzzle sheet.** The maneuver hover previews list "Protection gained/lost", the new threat cells and a one-line "If end phase now" HP forecast. Spotting that one maneuver turned a hit list into "resolved" was satisfying every time, and the forecasts were accurate every time I compared them. That is real craft.
- **The Crucible's A/B rhythm.** Inner ring pulse (Expand dodges), outer pulse in Phase 2 (Contract dodges), then the turnable sector (rotation dodges). Shape and rotation answer different beats, which is the closest the prototype comes to the stated question.
- **The Expand/Contract tension is real in the patrol.** Spread shrinks the Censer's splash and unlocks Impale (6), but isolates the target of the Harrier (7 against 4). Compact keeps links Close for Shelter. That is a trade, and I felt it in patrol-1 (Ugallu 18 to 8).
- **Shelter against a specific known hit** (Girtablilu at 5 HP, twice) was the one place I felt like a defender.

### What was flat

- **There is no uncertainty.** Every enemy action is announced, every consequence is previewed and the forecast is exact, so each round became arithmetic. After round one the right move was nearly always visible: pick the maneuver with "resolved", then spend all three actions on damage.
- **A dominant line.** Expand, then Impale 6 + Claw 4 + Gale 3 (13 a round) won patrol-1 in 3 rounds and Collector-1 in 3 rounds. Nothing the enemy does punishes that line enough. Shelter and Crosswind mostly weren't worth an action slot.
- **Rotation is a free dodge, not a decision.** I used it to step out of turnable sectors and to move who stands in the boss's front. It never forced a hard choice, because one rotation per round and one shape change per round were usually both available and one of them was always safe.
- **Hardly any losing line.** I won six for six. The one real brush with defeat (crucible-2) came from my own driver mistake plus a deliberately bad plan.

### What was confusing

- **"Protection: ugallu → censer"** (and later "girtablilu → crucible") is easy to misread. It means Ugallu stands in the Warder's or boss's front, so Ugallu's attacks on that target lose 2 damage. I only understood it from the "protection -2" line in the target preview.
- **A maneuver preview does not include the ability I have selected, and does not warn that it breaks a planned Shelter.** Shelter needs a Close ally; Expand makes all links Stretched and silently disables Shelter targets. I walked into this in crucible-2 round 5. Because attack ordering is Warder, Censer, then the Harrier, Shelter also "wastes" points on small first hits (it took 3 off a 3-point splash and left the Harrier's 4 whole).
- **"Selected: ..." keeps showing a spent selection** after Confirm (see Defects).
- **Phase 2 is barely announced.** The status panel changes to "Phase 2" and the pulse moves to the outer ring, but there is no event that made me feel the phase change.

### How each encounter felt

- **Patrol.** A target-order puzzle: Censer first (splash plus ward), Harrier second (isolation damage), Warder last. The three enemies are different enough that the order mattered, and the wounded presets changed the opening. It ended in three or four rounds with a clear dominant opening, so it is a good teaching fight and a weak test of the formation idea.
- **Crucible.** The most formation-driven. Every round asked "which shape or rotation dodges this beat?", and Brood HP was a real budget once I stopped dodging (crucible-2). It was also the longest (6 and 9 rounds) and the only encounter where I lost Brood.
- **Collector.** The most complicated on paper (moving boss, ward range, two adds) and the easiest in play. The Warder's ward only counts if a Brood stands in its front, and the boss moves out of range most rounds, so I could skip the adds and kill the boss in 3 rounds. After the adds were dead the fight was just a sweep to dodge. It did not feel like a different fight so much as a shorter patrol.

### What I think of the maneuvers

- **Expand and Contract mattered, and when:** to dodge ring-shaped fixed areas, to change splash and isolation, and to switch between Impale and Shelter. They are the heart of the experiment and worked.
- **Rotate mattered less:** it dodged turnable sectors and sometimes moved protection, but as a free action with usually one safe answer it rarely cost me anything. Crosswind was only a second way to do what rotation already did.
- **Would removing them remove decisions?** Removing Expand/Contract would remove the Crucible and most of the patrol's tension. Removing rotation would remove very little.

### What I would change first

1. Make the Expand → Impale + Claw + Gale burst cost something each round: more enemy pressure on a Spread formation, or a smaller gap between Impale (6) and Sting (4), so the "attack every action" line is not also the safe line.
2. Make the adds and the ward matter in the Collector: a support range that covers more than the boss's current slot, or a ward that reaches the formation's front more often.
3. Warn in the maneuver preview when a maneuver would disable a selected or planned ability (for example "Shelter no longer legal: links Stretched"), and reword "Protection: X → Y".

Disagreements with the design, stated plainly: full announcement plus exact forecast makes this a solved-by-reading game for an AI, and I suspect also for many humans after a few rounds. If hidden information is not wanted, then the pressure budget has to do the work the uncertainty would have done.

## 4. Defects

- **D1 (cosmetic, not attempt-affecting).** After Confirm, the `#selection` text still reads "Selected: ugallu / claw / warder. Selection spends no action." while feedback says "Action resolved." and the Confirm button is disabled with the label "Confirm Claw → Warder (Select a legal ability target)".
  Repro: `/?play=patrol`, click Ugallu, Claw, Warder, then Confirm ability; read the selection line and Confirm button. Evidence: `sonnet-stale-selection.png`. I did not investigate whether the stale label can mislead beyond looking wrong.
- No other confirmed defect. Not a defect but a hazard: Shelter targets become `illegal-target` after Expand and nothing warns about it (crucible-2 round 5, my error).
- **Contamination:** none of the six attempts was contaminated by a defect. Crucible-2 round 5 and following were affected by my own mistake, described in the log.

## 5. Screenshots

- `sonnet-patrol-preview-claw-protection.png`: patrol round 1, Claw on the Censer selected; shows the "protection -2" line and the full forecast text block.
- `sonnet-crucible-phase2-announced.png`: Crucible round 4, Phase 2 announced, outer ring marked for the pulse while Spread.
- `sonnet-collector-start.png`: Collector round 1, readout "Warder → Collector support: out-of-range (3/2)".
- `sonnet-stale-selection.png`: D1.

## 6. Limits

I am an AI agent driving a headless Chrome through CDP, not a human. I read the DOM text and viewed a handful of screenshots; I did not judge animation timing, feel, art or sound, and I made no use of real-time reflexes (the game is turn-based and has a 400 ms feedback lock). What this evidence can show: that the rules produce the traces above, that the previews matched the outcomes in the rounds I compared, which choices an analytical player finds dominant, and where the interface confused me. It cannot show human enjoyment, frustration, discoverability for a new human, or whether a human would find these lines or enjoy them. My "interesting" and "flat" are descriptions of my analysis, not experience of fun. All six attempts used one tester-model and one family of strategies (burst plus dodge), so the dominant line I found may be partly a product of my own method.

## Phase 2: checklist

pending
