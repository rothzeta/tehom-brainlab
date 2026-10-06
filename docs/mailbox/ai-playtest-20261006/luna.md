task: "AIP2-2 luna phase 1 blind play"
status: complete
outcome: "Completed all six UI-driven attempts and the phase 2 checklist from those records; no extra attempt was run. All six reached victory, with one observed preview mismatch and a blinding protocol violation disclosed below."
tested_revision: 41934ee050894c65c72f8ab06dceb9b7e181d8a8
phase2_evidence_revision: 59dfa8e4d609c348863aeb57bcba40ff906c745e
artifacts:
  - docs/mailbox/ai-playtest-20261006/luna.md
  - docs/mailbox/ai-playtest-20261006/luna-patrol-1.json
  - docs/mailbox/ai-playtest-20261006/luna-patrol-2.json
  - docs/mailbox/ai-playtest-20261006/luna-crucible-1.json
  - docs/mailbox/ai-playtest-20261006/luna-crucible-2.json
  - docs/mailbox/ai-playtest-20261006/luna-collector-1.json
  - docs/mailbox/ai-playtest-20261006/luna-collector-2.json
  - docs/mailbox/ai-playtest-20261006/luna-patrol-r4-preview-mismatch.png
  - docs/mailbox/ai-playtest-20261006/luna-crucible-r4-preview.png
  - docs/mailbox/ai-playtest-20261006/luna-collector-r1.png
verification:
  - "Each exported attempt replayed with POC001_MODE=host just poc-001-replay; all six returned ok=true and victory."
  - "Observed terminal UI state for all six attempts was victory."
  - "bun .agents/skills/ruach-handoff/scripts/validate.ts docs/mailbox/ai-playtest-20261006/luna.md --repo /opt/dev/tehom-brainlab-aiplay2: ok=true, no diagnostics."
review: not-run
discoveries:
  - "Patrol attempt 1 showed conflicting current-intention and End phase preview text for the Warder; see defect trace and screenshot."
  - "Shape changes and rotation changed incoming forecasts in all three encounters; the most legible examples were the Crucible ring patterns and Collector local sweeps."
  - "I accidentally read the optional design brief through its Decision record before playing, so these attempts are not a fully unprimed baseline."
blockers: []

# Luna AI playtest — phase 1

## Attempts

| Encounter | Preset | Approach | Rounds | Outcome | Final Brood HP | Record | Replay |
|---|---|---|---:|---|---|---|---|
| Patrol 1 | Healthy | Expand to avoid the Censer splash, protect Ugallu, then remove the splash and marked attackers. | 4 | Victory | U 1/18 · G 11/14 · P 14/14 | [luna-patrol-1.json](./luna-patrol-1.json) | Matched: yes |
| Patrol 2 | Wounded Girtablilu | Expand and focus the Harrier while Girtablilu was in immediate danger; then clear the Censer and Warder. | 3 | Victory | U 12/18 · G 2/14 · P 14/14 | [luna-patrol-2.json](./luna-patrol-2.json) | Matched: yes |
| Crucible 1 | Phase one | Spread to avoid the inner pulse; contract for phase two's outer pulse; rotate away from the B-beat sector. | 6 | Victory | U 4/18 · G 12/14 · P 12/14 | [luna-crucible-1.json](./luna-crucible-1.json) | Matched: yes |
| Crucible 2 | Phase two — diagnostic start | Stay compact against the outer pulse, use Crosswind once, then rotate during B beats to clear threatened Brood. | 4 | Victory | U 14/18 · G 7/14 · P 10/14 | [luna-crucible-2.json](./luna-crucible-2.json) | Matched: yes |
| Collector 1 | Healthy | Expand, kill the Censer, rotate to avoid local sweeps, then kill the Warder before focusing the boss. | 5 | Victory | U 16/18 · G 14/14 · P 14/14 | [luna-collector-1.json](./luna-collector-1.json) | Matched: yes |
| Collector 2 | Wounded Ugallu | Initially rush the Collector; after Ugallu's low forecast, kill the Warder and Censer, then return to the boss. | 5 | Victory | U 5/18 · G 11/14 · P 11/14 | [luna-collector-2.json](./luna-collector-2.json) | Matched: yes |

All six browser exports replayed successfully. Replay reported, in table order: 17 commands / round 4; 11 / round 3; 26 / round 6; 16 / round 4; 22 / round 5; and 21 / round 5. Each ended in `victory`.

## Decision logs

“At the time” records what I chose from the visible board, intentions, ability labels, and forecast. “Hindsight” records what the resulting UI taught me. Damage/HP values below are the visible forecasts or resulting UI values, not human balance judgments.

### Patrol 1 — Healthy

| Round | At the time | Hindsight |
|---:|---|---|
| 1 | The preview showed the Censer splash covering the compact group and Ugallu facing two focused marks. Expand separated Pazuzu from the splash; Shelter on Ugallu; Sting and Gale into the Censer. I also tried clockwise rotation after its forecast left the HP outcome unchanged. | The Censer fell to 3 HP and the end forecast left Ugallu and Girtablilu at 11, Pazuzu at 14. Expand visibly reduced splash exposure, but it also stretched every link. Rotation changed protection relationships without changing this patrol's incoming HP forecast. |
| 2 | The Censer still threatened the party and Ugallu's end forecast was lethal without protection. Shelter Ugallu, Sting the Censer, then Gale the Warder. | Girtablilu's Sting finished the Censer; the Warder fell to 9 HP. Ugallu survived at 4 after the phase. |
| 3 | Both remaining marks named Ugallu. The Harrier had 13 HP; Claw, Impale, and Gale previews showed 4, 6, and 3 damage, enough to remove it before resolution. | The Harrier died and the next forecast showed Ugallu surviving the Warder's hit at 1 HP. |
| 4 | The current intentions panel named Ugallu for the Warder, but the End phase preview named Girtablilu and also forecast Ugallu taking 3. I chose Shelter on Ugallu, then Impale and Gale on the 9 HP Warder, ending the fight before another phase. | The preview conflict is the defect recorded below. I did not commit that End phase, so I cannot say which target the transition would actually have resolved. The Brood won with Ugallu at 1 HP. |

**Defect contamination:** yes. The contradictory preview affected my round 4 decision and ended my ability to compare the forecast with a committed resolution.

### Patrol 2 — Wounded Girtablilu

| Round | At the time | Hindsight |
|---:|---|---|
| 1 | Girtablilu began at 5 HP and the End phase forecast reduced it to 0. Expand kept the other two out of its splash, but did not save Girtablilu. I instead used Impale, Claw, and Gale on the Harrier, whose mark also targeted Girtablilu. | The three visible damage previews totaled 13 and killed the Harrier. With its hit removed, Girtablilu ended at 2 HP. Expanding was less useful for the marked victim than removing the Harrier. |
| 2 | The Censer had 10 HP and still declared a splash. Impale plus Claw previewed 6+4, enough to kill it; Gale chipped the Warder. | Killing the Censer immediately stopped its splash. Spread kept the remaining threats apart; Ugallu took the Warder's hit while Girtablilu stayed at 2. |
| 3 | Only the Warder remained at 9 HP. Claw previewed 4, and Impale previewed 6, so those two attacks would end the encounter. | The Warder died in the player phase. Victory at round 3 left Girtablilu at 2 HP. |

**Defect contamination:** no observed mismatch affected this attempt.

### Crucible 1 — Phase one

| Round | At the time | Hindsight |
|---:|---|---|
| 1 | Compact preview forecast 5-damage inner pulse hits across the group; Expand changed the forecast to a 3-damage mark on Ugallu only. I expanded, then used Claw, Impale, and Gale on the boss. | The boss fell from 60 to 49; only Ugallu lost HP. This was the clearest early example of shape changing who the area could reach. |
| 2 | Spread kept the Brood outside the phase-one B sector; its only forecast damage was the mark on Ugallu. I kept the shape and attacked with all three Brood. | Boss HP fell to 38; Ugallu went to 12. Girtablilu's Impale was reduced by the displayed protection relation. |
| 3 | The phase-one A pulse again missed the spread formation. I repeated the attacks; the boss crossed the 30 HP threshold during this round. | The display kept phase one through the committed attacks and changed to phase two at the next announcement, which made the phase boundary readable. |
| 4 | In phase two A, Spread forecast the outer pulse hitting the group. Contract changed the forecast to the smaller creature-following splash on all three. I contracted and attacked. | The boss fell to 18 HP; each Brood took 2. Contract was a clear survival choice. |
| 5 | Compact faced phase-two B. End preview showed the fixed sector hitting Girtablilu and Pazuzu while Ugallu took the mark. Clockwise rotation moved all three out of the sector; I attacked the boss. | Girtablilu and Pazuzu avoided the sector damage; Ugallu took the marked hit and finished at 4 HP. Rotation mattered more here than adding another attack. |
| 6 | The phase-two A outer pulse was safe in Compact, and three attacks previewed lethal damage to the 9 HP boss. | Victory arrived before enemy resolution; final HP was Ugallu 4, Girtablilu 12, Pazuzu 12. |

**Defect contamination:** no observed mismatch affected this attempt.

### Crucible 2 — Phase two diagnostic start

| Round | At the time | Hindsight |
|---:|---|---|
| 1 | The diagnostic preset began at 30 HP in phase two. Compact avoided the outer pulse, though its splash reached all three. Ugallu's Claw preview was only 2 through protection. Crosswind anticlockwise showed the boss turning, but did not remove Ugallu's protection relation; Girtablilu's Sting preview then showed 4 damage. | The turn changed the facing but was a low-damage use of Pazuzu's action. The encounter still felt survivable because Compact limited the incoming hit to 2 each. |
| 2 | The B-beat End phase forecast showed Ugallu and Girtablilu hit; clockwise rotation changed it to Girtablilu taking only the mark. I rotated and attacked. | The B-beat rotation saved four forecast damage to Ugallu and four to Girtablilu. |
| 3 | The phase-two A pulse was outside Compact. I repeated Claw, Sting, and Gale against the 15 HP boss. | The boss reached 6 HP; all three remained able to act. |
| 4 | The B-beat forecast threatened Girtablilu lethally. Clockwise rotation reduced its forecast loss to 3, after which Claw and Sting previewed enough damage to kill the boss. | Victory arrived before the threatened phase. Final HP was U14, G7, P10. |

**Defect contamination:** no observed mismatch affected this attempt.

### Collector 1 — Healthy

| Round | At the time | Hindsight |
|---:|---|---|
| 1 | Compact forecast fixed attacks across Ugallu and Girtablilu. Expand moved the group off the declared cells and isolated the Censer's splash more clearly. Claw, Sting, and Gale previewed enough to kill the 10 HP Censer. | The Censer died before its attack resolved; Ugallu took only 2 from the Warder and the Collector moved between rounds. |
| 2 | The Warder was in support range of the Collector after its move, and its sweep forecast threatened Girtablilu. Clockwise rotation removed the incoming fixed-area hits; I used Claw and Impale to kill the Warder, then Gale on the boss. | Killing the Warder removed the support relation. The visible “destination ward” preview helped me see that the Warder corpse would not protect the Collector. |
| 3 | The local sweep again forecast 5 damage to Girtablilu. Rotation changed the declared cells to resolve without Brood damage. I used all attacks on the Collector. | The Collector lost 13 HP while Girtablilu avoided the sweep. It relocated at end phase, changing the next set of threatened cells. |
| 4 | The next sweep again marked Girtablilu; clockwise rotation cleared those cells. I dealt another 13 to the Collector. | No Brood lost HP this phase. The boss reached 7 HP. |
| 5 | The Collector had 7 HP; Claw previewed 4 and Sting 4, enough to finish it before its sweep. | Victory at round 5; all Brood HP remained healthy except the earlier Warder hit on Ugallu. |

**Defect contamination:** no observed mismatch affected this attempt.

### Collector 2 — Wounded Ugallu

| Round | At the time | Hindsight |
|---:|---|---|
| 1 | Ugallu began at 7 HP and the compact forecast killed it. Expand reduced the forecast to 2 damage on Ugallu and 3 on Girtablilu. I tried the boss-rush approach: Claw, Impale, Gale on the unprotected Collector. | The Collector lost 13 HP; Ugallu ended at 5. This was a viable opening, but the next forecast made clear that staying on the boss would leave Ugallu exposed. |
| 2 | Clockwise rotation reduced the current fixed-area damage to Girtablilu and put Ugallu at 3 forecast HP. I switched to Claw and Impale on the Warder, then used Gale on the Collector. | Removing the Warder stopped its focused hit and future support. The Collector had 20 HP; the Censer remained. |
| 3 | The End phase preview showed Collector damage on Girtablilu and Censer splash on Ugallu. Clockwise rotation removed the fixed area from Brood cells; Claw and Impale killed the Censer, and Gale hit the Collector. | Killing the Censer before resolution protected the wounded Ugallu from the splash. The Collector had 17 HP; Brood HP stayed at 5/11/11. |
| 4 | The next local sweep threatened Girtablilu for 5. Clockwise rotation cleared it, so I kept attacking the Collector. | The boss fell to 4 HP without another Brood hit. |
| 5 | Claw previewed lethal damage to the 4 HP Collector, so I committed it. | Victory before the sweep; final HP U5, G11, P11. |

**Defect contamination:** no observed mismatch affected this attempt.

## Free opinions

- **Interesting:** The preview loop was the strongest part for me as a UI-driven player. It showed when a one-click rotation turned a forecast from multiple Brood being hit to no one being hit. The Crucible's phase A/B rhythm made the same shape carry different risks, and the Collector's relocation made the set of threatened cells change round to round.
- **Flat:** The attack turns often settled into the same sequence: Ugallu Claw, Girtablilu Impale or Sting, Pazuzu Gale. The action economy is easy to understand, but repeated boss attacks became arithmetic. The patrol felt most static because several intentions kept following the same Brood identity regardless of where the triangle rotated.
- **Confusing:** The Protection line and the disabled `Impale (illegal-ability)` label did not always tell me why an attack was reduced or unavailable. The preview often supplied the damage value, but I had to infer which relationship mattered. I also had to learn by trying that Spread could remove non-self Shelter targets because its links were stretched.
- **Encounter differences:** The patrol was about prioritizing which marked enemy to remove and keeping a vulnerable Brood alive. The Crucible was the clearest formation encounter: ring choice and rotation had immediate visible payoffs. The Collector felt like a lighter version of that spatial loop, with the extra decision to remove the Warder so it stopped supporting the boss. All three still shared a similar three-attacks-per-round rhythm.
- **Rotate / Expand / Contract:** All three mattered in at least one encounter. Expand kept Brood off the Crucible's inner pulse and reduced local splash overlap; Contract did the reverse for the Crucible's outer pulse; rotation repeatedly cleared a Crucible sector or a Collector sweep. In the patrol, rotate often left roster-targeted marks unchanged, while expanding changed splash recipients. Maneuvers mattered most when forecasts named actual cells; they felt decorative when a mark simply followed a chosen Brood.
- **What I would change first:** I would make the preview state internally consistent before changing balance, then make protection and ability unavailability explain their cause in the same place as the damage forecast. As a design change, I would make at least one ordinary patrol threat care about formation more consistently so the maneuver lesson is not concentrated in the boss routes.

## Defects

### Patrol 1: current intention and End phase preview disagree

**Reproduction:** open `/?play=patrol` with Healthy; expand in round 1; Shelter Ugallu and use Sting/Gale against the Censer; in round 2 shelter Ugallu, finish the Censer and damage the Warder; in round 3 kill the Harrier; in round 4, while Warder is the only living enemy, focus **End phase**. The current intentions panel says `Warder: follows creature ugallu · marked-hit → ugallu`. The preview says `warder: follows creature (-2,0) → girtablilu` while its damage lines say `Ugallu: HP 1 → 0 (3 damage ...)`. Both are visible at once in [luna-patrol-r4-preview-mismatch.png](./luna-patrol-r4-preview-mismatch.png).

This is a verified same-screen preview mismatch. I did not commit End phase in that state, so I did not verify which target the transition would actually hit. The attempt is marked defect-contaminated because I changed my action plan after seeing the contradiction.

## Screenshots

- Patrol opening and the preview conflict: [luna-patrol-start.png](./luna-patrol-start.png), [luna-patrol-r4-preview-mismatch.png](./luna-patrol-r4-preview-mismatch.png), [luna-patrol-victory.png](./luna-patrol-victory.png).
- Crucible opening, phase-one spread, phase-two compact forecast, and victory: [luna-crucible-start.png](./luna-crucible-start.png), [luna-crucible-r1.png](./luna-crucible-r1.png), [luna-crucible-r4-preview.png](./luna-crucible-r4-preview.png), [luna-crucible-victory.png](./luna-crucible-victory.png). Diagnostic phase-two start and finish: [luna-crucible-phase2-start.png](./luna-crucible-phase2-start.png), [luna-crucible-phase2-r2.png](./luna-crucible-phase2-r2.png), [luna-crucible-phase2-victory.png](./luna-crucible-phase2-victory.png).
- Collector opening, a local sweep, and victory: [luna-collector-start.png](./luna-collector-start.png), [luna-collector-r1.png](./luna-collector-r1.png), [luna-collector-r3.png](./luna-collector-r3.png), [luna-collector-victory.png](./luna-collector-victory.png). Wounded-Ugallu attempt: [luna-collector2-start.png](./luna-collector2-start.png), [luna-collector2-r2.png](./luna-collector2-r2.png), [luna-collector2-r4.png](./luna-collector2-r4.png), [luna-collector2-victory.png](./luna-collector2-victory.png).
- Wounded-Girtablilu patrol: [luna-patrol2-start.png](./luna-patrol2-start.png), [luna-patrol2-r1.png](./luna-patrol2-r1.png), [luna-patrol2-victory.png](./luna-patrol2-victory.png).

All screenshots were captured from the visible browser UI. The JSON exports are the six native attempt files listed in the Attempts table.

## Limits and blinding

I am an AI agent operating a headless Chrome browser, not a human player. This evidence can show that the UI exposes certain forecasts, that I could form tactics from them, and that the exported commands replay. It cannot establish human enjoyment, frustration, legibility, or whether these encounters are fun for people.

I also violated the unprimed-reading restriction before the first attempt: when reading the optional design brief, my broad file range accidentally extended through its `Decision record`. That disclosed designer/user context before I played. I did not read `docs/plans/`, `docs/CURRENT.md`, `docs/TASK_LOGS.md`, other mailbox files, or `docs/playtests/`, but this does not restore the blind baseline. Treat all six opinions as blinding-compromised AI evidence; only Patrol 1 was additionally contaminated by the observed UI defect.

`poc-001-dev` first failed because Docker was inaccessible. The assignment's host-mode option succeeded after local socket permission was granted, and the UI was served on port 5192. Replay verification also used the documented host mode. No application source, tests, plans, ADRs, or protected documents were modified.

## Phase 2: checklist

1. **Split maneuvers:** Patrol 1 round 1 is the only same-phase use I recorded: Expand, then clockwise rotation. The phase 1 log shows both options available again in round 2, but I did not test the reverse order or preserve a readout proving how clearly each spent state was labeled. (Patrol 1, rounds 1–2.)
2. **Patrol difficulty:** No. Both patrols ended in victory, but the maneuvers did not make the patrol trivial: Patrol 1 finished with Ugallu at 1 HP, and Patrol 2's wounded Girtablilu survived at 2 HP only after I killed its marked Harrier. Target priority mattered more than using every maneuver. (Patrol 1, rounds 3–4; Patrol 2, round 1.)
3. **Shelter on Ugallu:** It looked worthwhile when the forecast threatened Ugallu, but I did not run a controlled no-Shelter comparison. In Patrol 1, Shelter was part of keeping Ugallu alive through dangerous rounds; the fight ended with 1 HP. (Patrol 1, rounds 1–4.)
4. **Protected Censer / Impale:** Not observed as the requested inside-versus-outside comparison. In Patrol 1 round 1, Girtablilu's Impale was disabled in Compact and became available after Expand, but I chose Sting against the Censer instead. Expand was for the splash forecast, not a test of Impale damage or Warder-front positioning. The damage difference and whether it should change position remain unknown. (Patrol 1, round 1.)
5. **Impale with a fallen Brood:** Not observed. No Brood fell in any of the six attempts; all six victories retained all three. (All attempts, final state.)
6. **Shelter and Crosswind:** I did not use both in every encounter. Shelter appeared in Patrol 1, not Patrol 2, either Crucible, or either Collector. Crosswind appeared only in Crucible 2 round 1. In the other encounters I spent the actions on attacks or shape/rotation choices that addressed the visible threats; I did not find a reason to use these abilities in every fight. (Patrol 1, rounds 1–2; Crucible 2, round 1.)
7. **Crucible phase one:** Reacting to the turnable sector felt like choosing a rank, not a chore: the forecast showed which Brood the sector would hit, and the phase-one Spread formation avoided the B sector. I did use Crosswind on the boss in Crucible 2 round 1, but that was a phase-two diagnostic start and not instead of a phase-one rotation. I rotated during phase-two B beats. (Crucible 1, rounds 1–3 and 5; Crucible 2, rounds 1–2.)
8. **Threshold transition:** Crucible 1 crossed the 30 HP threshold during round 3; the screen stayed in phase one for those committed attacks and showed phase two at the next announcement. I did not record or notice an explicit “pending” indicator, so I cannot confirm its wording or presence. (Crucible 1, rounds 3–4.)
9. **Crucible phase two:** Compact held against the outer pulse in Crucible 1 round 6 and Crucible 2 rounds 1 and 3. It did not solve every beat: Crucible 1 contracted for the phase-two A pulse in round 4 and rotated for B in round 5; Crucible 2 rotated for B in rounds 2 and 4. I never needed both maneuvers in one phase-two round. (Crucible 1, rounds 4–6; Crucible 2, rounds 1–4.)
10. **Boss self-guard:** Girtablilu was in the displayed guard front in Crucible 1 round 2; Ugallu was in it at the start of Crucible 2. It mattered to damage readouts: Girtablilu's Impale was reduced to 4 in Crucible 1, and Ugallu's Claw preview was 2 in Crucible 2. (Crucible 1, round 2; Crucible 2, round 1.)
11. **Collector movement preview:** Yes. End-phase preview showed the Collector's next tile and the next sweep cells well enough to plan around them; for example, Collector 1 round 1 previewed `(1,1) → (-1,2)`. Its relocation then changed the threatened cells in later rounds. (Collector 1, rounds 1 and 3; Collector 2, rounds 1–2.)
12. **Warder support:** Yes, the displayed support relation moved in and out of range as the Collector moved. In Collector 1 it entered range by round 2; in Collector 2 the boss was initially unprotected in round 1, then the Warder was in support range in round 2. I used the opening to damage the unprotected boss in Collector 2, then killed the Warder in round 2; Collector 1 killed the Warder once it entered support range. (Collector 1, rounds 1–2; Collector 2, rounds 1–2.)
13. **Add order and Warder tile:** Collector 1 killed the Censer first to stop its splash, then the Warder to remove support. Collector 2 started by damaging the unprotected boss, then killed the Warder because its hit threatened the wounded Ugallu, and killed the Censer next. In Collector 1, the preview showed the boss moving onto the Warder's former tile after its death; I observed support removal, but no separate tactical effect from the shared tile. (Collector 1, rounds 1–3; Collector 2, rounds 1–3.)
14. **Collector routine:** “Spread, rotate to dodge” became a repeated pattern, especially in Collector 1 rounds 3–4 and Collector 2 rounds 3–4. The Warder's protection made me prioritize killing it, but I did not hold formation for the ward front; the sweep forecast drove the rotation choice. (Both Collector attempts, rounds 2–4.)
15. **Movement and targets:** In Patrol 1, Expand changed Censer splash exposure, while roster-following marks kept targeting the same Brood; Patrol 2 showed that removing the Harrier mattered more than expanding around its mark. In the Crucible, formation and rotation changed which Brood was hit, while attacks stayed on the boss. In the Collector, rotation avoided local sweeps and add kills changed protection/threats, but rotations often settled into a repeated dodge. Patrol 1's preview mismatch also limits confidence in its round-4 targeting evidence. (Patrol 1, rounds 1 and 4; Patrol 2, round 1; Crucible 1, rounds 1, 4–5; Collector 1, rounds 2–4.)
16. **Holding formation:** Yes. Compact was right against the Crucible phase-two outer pulse; in Crucible 1 round 6 it also supported a quick kill before the next attack. Holding the shape did not mean holding position on every beat: other rounds called for rotation or contraction. (Crucible 1, rounds 4–6; Crucible 2, rounds 1 and 3.)
17. **Value of maneuvers:** Yes. Removing them would erase decisions I valued most in the Crucible, where formation changed exposure to pulses and rotation cleared a sector, and in the Collector, where previews let me rotate away from sweeps. The patrol gained less from rotation because its marks often followed a Brood member. (Crucible 1, rounds 1, 4–5; Collector 1, rounds 2–4; Patrol 1, round 1.)
18. **Range restriction to try:** I would test limiting Girtablilu's Impale to targets within hex distance 2. It may make formation and placement matter to attack choice, while preserving the broader reach of the other attacks. This is a design hypothesis; I did not test attack range in these six attempts (for example, Crucible 1 round 1 used Impale on the boss from Spread, without probing a range boundary).
