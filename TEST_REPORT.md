# Validation and testing

## 22 December 2026 round 6 (team credits, placement and pose fixes, learning changes)

| Area | Result |
| --- | --- |
| Unity | Batch `GenerateValidateBuild` generated 42 signs and 70 stations. Validation passed and the Windows x86-64 build succeeded. |
| Runs | `FIRST RESPONSE SMOKE PASSED` in an English run and in an Arabic playthrough. New checks: all five creators listed, hands outside a rough body outline in eight poses, breathing and response hidden until checked. |
| Review | Captures were reviewed by eye. Sound (footsteps, arrival siren) and mouse play were not tested by a person. |

## 10 December 2026 round 5 (agonal gasp, electric shock clarity, laundry water sound, Arabic restored)

| Area | Result |
| --- | --- |
| Unity | Batch `GenerateValidateBuild` generated 45 signs and 71 stations. Scene validation passed. The Windows x86-64 build succeeded (342,374,155 bytes). |
| Runs | `FIRST RESPONSE SMOKE PASSED` (exit 0) in an English run and in an Arabic playthrough (`-fr-arabic-playthrough`), all seven rooms, no failed checks. |
| Agonal breathing | The old clip was a run of short bursts that sounded like laughter. It is now two different slow, deep snoring inhalations (about 1.8 s each, pitched down) with a faint breath out, 7.2 s and 8.8 to 10.3 s apart, and nothing in between. Analysis of the envelope shows no 3 to 8 Hz rhythm (the rate of laughter). Gasping stops when compressions start and during the breathing check. |
| Laundry care | The order is: switch off the power, check response and breathing (CPR if not breathing normally), call 997, and only then cool the electrical burn. A new check confirms that cooling is refused until 997 has been called. The prompts, feedback and handbook say "cool the electrical burn", say that the water does not treat the shock, and say that every electric shock casualty needs hospital assessment. The drowsy casualty stays lying still while clean, cool water is poured slowly over the hand in a thinner stream. |
| Laundry sound | `RinseWater` (a tap running over a hand, low-passed) replaces the jug pour. It is fully spatial at the hand, with linear roll-off, and about 6 dB under the kitchen tap. A check confirms that it plays during cooling. |
| Arabic | All Arabic wording is restored to the version from before round 4 (commit ae80f2b). New and changed laundry strings are written in the same style. `ARABIC_GLOSSARY.md` was removed. The speech-panel layout fix is kept. The laundry screens were reviewed in both languages. |

Captures and logs are in `Builds/QA/r5-smoke-en` and `Builds/QA/r5-smoke-ar`. The build log is `Builds/QA/r5-build.log`.

## 10 December 2026 round 4 (alignment, modelled props, injuries, Saudi Arabic)

| Area | Result |
| --- | --- |
| Unity | Batch `GenerateValidateBuild` generated 45 signs and 71 stations. Scene validation passed. The Windows x86-64 build succeeded (342,339,835 bytes). |
| Runs | `FIRST RESPONSE SMOKE PASSED` (exit 0) in an English run and in an Arabic playthrough (`-fr-arabic-playthrough`), all seven rooms, no failed checks. |
| Alignment | Wounds, hives, flushing, the toothpaste smear and the gauze wraps are skinned overlays built from the casualty's own skin triangles. Checks confirm the gauze wrap is skinned, the pressure bandage is shown, the exit burn is on the back of the hand and the three hive patches are skinned and active. The drain swirl sits on the plughole. |
| Injuries | Close-ups of the scald, toothpaste, laceration, pressure bandage, entry and exit burns, hives, facial swelling (front and side) and the face after adrenaline were captured in room light and under an examination lamp (`r4-01` to `r4-15`). A check confirms that the lip and eyelid swelling is present and drops after adrenaline. |
| Props | Each modelled prop is checked as shown in its room and captured (`r4-16` to `r4-25`): range cooker (hot-hob lamp lit on arrival), pan with hot oil, gauze pack, toothpaste tube, table saw, emergency stop, washing machine, damaged lead, extension socket and biscuit packet. |
| Arabic | 153 strings rewritten in common Saudi terms (withdrawn in round 5). Handbook, credits, results and in-room screens were reviewed in the Arabic run with no clipping. The casualty's speech has its own panel and the timer has a backing, which fixes the break-room overlap. |

Captures and logs are in `Builds/QA/round4-review` (`english/`, `arabic/`, both player logs and the build log). The stage reviews are in `Builds/QA/round4-stage1-review` to `round4-stage4-review`.

## 10 December 2026 realism release

| Area | Result |
| --- | --- |
| Unity | Batch `GenerateValidateBuild` generated 45 signs and 71 stations across the hub and seven rooms. Scene validation passed. The Windows x86-64 build succeeded (314,284,415 bytes). Validation also confirms that each of the eight recorded clips loads and has import normalisation off. |
| Runs | `FIRST RESPONSE SMOKE PASSED` (exit 0) in an English run and in an Arabic playthrough (`-fr-arabic-playthrough`). All seven rooms passed in both, with no failed checks. |
| Hands | The first-person hands are shown for gloved pressure, CPR, back blows, abdominal thrusts, the AED pad and the auto-injector. Close-ups for each were captured and reviewed. Gloves switch the hands to nitrile. |
| Sound | Checks confirm the recorded tap loop, the jug pour during the laundry rinse, the anaphylaxis wheeze before adrenaline and its stopping afterwards. Levels were set by measurement (RMS and peak). The smoke run cannot listen to the mix. |
| Water | Checks confirm the drain swirl and the foam while the tap runs, and that the cooled skin is wet during and after cooling. |
| Wounds | Checks confirm the scald decal and the hives on the skin, and the exit burn on the other side of the hand. They also confirm that the floor blood pool grows while bleeding is uncontrolled and stops growing under pressure. |
| Laundry and break room | Checks cover supply isolation before contact, the live-contact error, the breathing check, the rejection of wrong diagnoses and treatments (faint, ice, asthma, inhaler), cooling and covering the burns, seating the casualty, and the pen's cap, thigh placement, hold and time. |

Captures and logs are in `Builds/QA/final-review` (`english/`, `arabic/`, both player logs and the build log). The stage reviews are in `Builds/QA/stage3-review` (hands) and `stage4-review` (sounds, water and wounds).

## 9 December 2026 revision

| Area | Result |
| --- | --- |
| Unity | Batch `GenerateValidateBuild` generated 33 signs and 53 stations. Scene validation and the Windows x86-64 build passed. |
| Guidance | The smoke driver checks the **Next** hint target in the hub (Kitchen door), at each room's arrival (stove, emergency stop, chair, side table, weights), after the stove, and on the covering pickup. The hub shows the first-visit tutorial. |
| Results | The handover report shows the score, rating, objectives, corrections, best-score status and Next room in both languages. No button text wraps. |
| Resolutions | `FIRST RESPONSE SMOKE PASSED` (exit 0) at 1280 × 720 (Arabic playthrough), 1920 × 1080 (English) and 2560 × 1440 fullscreen (Arabic playthrough). Each run captures hub and room arrivals in both languages. |

Captures and logs are in `Builds/QA/improvements/run720`, `run1080` and `run1440`. The 720p, 1080p and 1440p hub, arrival, results and handbook captures were reviewed for Arabic shaping, right-to-left alignment, numerals and overlap. The audio changes (tones, ambience fade and ducking, gym gasps) were checked by code review only. The smoke run cannot listen to the mix.

## 30 November 2026 release

**30 November 2026** · Unity 6000.6.10f1 · Windows x86-64

### Checks

| Area | Result |
| --- | --- |
| Unity | The Editor generated 30 localized signs and 52 active stations. Scene validation and the Windows build passed. |
| Kitchen | The two decision windows, visual toothpaste consequence, stove and spill controls, equipment pickup, faucet, and covering passed. Cooling stayed at zero until the injured forearm met the stream. |
| Workshop | Bleeding particles, untreated deterioration, gloves, the emergency stop, physical pressure and the transition to controlled bleeding passed. Pressure required the equipped workshop dressing. The gloves-only attempt was rejected. |
| Restaurant | The emergency call was available before moving the chair. The chair prevented unsafe blows. The run checked the order of blows and thrusts, stopping after clearance, and CPR after an alternate choking collapse. |
| Living room | The chest-and-face breathing view opened. The side table blocked the recovery roll until moved. The recovery pose and monitoring completed. |
| Gym | Incorrect hand and pad aims were rejected. Correct aims worked from the kneeling view. Chest preparation required clearing the floor, the pads attached individually to bare skin, and shock remained gated until analysis and clearance. Post-shock CPR resumed from the same camera position. |
| Progress | Sequential unlocking, scoring after mistakes, best-score retention, final report, replay and reset passed with isolated saves. |

### How the game was checked

The Windows regression driver completed all five rooms and the choking-collapse replay at 1280 × 720 in a mixed English and Arabic run and at 1920 × 1080 with Arabic gameplay. The 1080p run used the extracted Windows archive. Captures were reviewed for the joined Arabic letters and diacritics, numerals, fit of the prompts, sink contact, gloves, pad placement, CPR framing, and the handbook and results. The driver invokes the game’s physics rays and action handlers and supplies simulated hold and rhythm inputs. The visual review used key gameplay captures.

Run the executable with `-fr-smoke "<new empty directory>" -logFile "<directory>/player.log"`. Add `-fr-arabic-playthrough` to run the later rooms in Arabic. The isolated run prints `FIRST RESPONSE SMOKE PASSED` and exits with code 0 on success. The test folders are under `Builds/QA` in the working project.

The cabinet opened and closed from the aisle, and the creator plaque was visible. Collision checks covered both sides of all five hub doorframes. The faucet switched off and back on, skin-to-stream contact passed, and applying the burn cover left the player in first person. The release checks included side-view sink and sofa captures and separate English and Arabic results captures for every room. Logs and images are in Builds/QA/cabinet-release/release720 and release1080.
