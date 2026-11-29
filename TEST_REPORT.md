# Validation and testing

**30 November 2026** · Unity 6000.6.10f1 · Windows x86-64

## Checks

| Area | Result |
| --- | --- |
| Unity | The Editor generated 30 localized signs and 52 active stations. Scene validation and the Windows build passed. |
| Kitchen | The two decision windows, visual toothpaste consequence, stove and spill controls, equipment pickup, faucet, and covering passed. Cooling stayed at zero until the injured forearm met the stream. |
| Workshop | Bleeding particles, untreated deterioration, gloves, the emergency stop, physical pressure and the transition to controlled bleeding passed. Pressure was available before calling or stopping the machine. |
| Restaurant | The emergency call was available before moving the chair. The chair prevented unsafe blows. The run checked the order of blows and thrusts, stopping after clearance, and CPR after an alternate choking collapse. |
| Living room | The chest-and-face breathing view opened. The side table blocked the recovery roll until moved. The recovery pose and monitoring completed. |
| Gym | Incorrect hand and pad aims were rejected. Correct aims worked from the kneeling view. Chest preparation required clearing the floor, the pads attached individually to bare skin, and shock remained gated until analysis and clearance. Post-shock CPR resumed from the same camera position. |
| Progress | Sequential unlocking, scoring after mistakes, best-score retention, final report, replay and reset passed with isolated saves. |

## How the game was checked

The Windows regression driver completed all five rooms and the choking-collapse replay at 1280 × 720 in a mixed English and Arabic run and at 1920 × 1080 with Arabic gameplay. The 1080p run used the extracted Windows archive. Captures were reviewed for the joined Arabic letters and diacritics, numerals, fit of the prompts, sink contact, gloves, pad placement, CPR framing, and the handbook and results. The driver invokes the game’s physics rays and action handlers and supplies simulated hold and rhythm inputs. The visual review used key gameplay captures.

Run the executable with `-fr-smoke "<new empty directory>" -logFile "<directory>/player.log"`. Add `-fr-arabic-playthrough` to run the later rooms in Arabic. The isolated run prints `FIRST RESPONSE SMOKE PASSED` and exits with code 0 on success. The test folders are under `Builds/QA` in the working project.
