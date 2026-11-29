# Validation and testing

**30 November 2026** · Unity 6000.6.10f1 · Windows x86-64 · Built-in Render Pipeline

## Editor and standalone

- Unity compiled, regenerated and validated the training scene. Generation registered 33 localized signs and 54 active stations, plus the alternate choking CPR station. The build report returned Succeeded. A clean Unity batch import of the source ZIP also passed scene validation and exited with code 0.
- The standalone path passed at **1280 × 720 in Assisted** and at **1920 × 1080 in Realistic**. The 1080p run launched from the extracted Windows ZIP. Both runs completed all five primary cases and the choking-collapse replay.
- The Windows mouse and keyboard were used on an isolated profile to select Arabic and Realistic, open Level Selection, enter the kitchen, pause, and adjust and save volume. The test profile recorded Arabic and Realistic without touching the player's normal profile.

| Check | Result |
| --- | --- |
| Navigation and physical interaction | Camera rays, CharacterController movement and wall collision, door hinge and trigger, and rigidbody equipment pickup passed. |
| Kitchen | Identification and treatment opened separately. The wrong diagnosis stayed on the first screen. The toothpaste preview froze the clock and preserved live treatment state. Selecting cooling still required the tap and physical hold. The close-up hit the cooling collider. Cooling did not progress before the injured skin met the water and finished once the hold completed. |
| Workshop | Bleeding particles activated. Simulated untreated deterioration appeared after the configured interval. Direct pressure before calling worked, and sustained pressure changed the case to controlled. |
| Restaurant | The water preview returned to treatment selection. Back blows, reassessment, clearance, the stop rule, and the delayed/replay collapse CPR path passed. |
| Living room | Normal breathing, the inappropriate CPR preview, recovery-position Animator transition, and monitoring passed. |
| Gym | Incorrect hand placement was rejected. Correct placement opened cadence practice. The outline appeared in Assisted and was hidden in Realistic. The physical AED power and shock controls, pad requirements, analysis, clearance, and post-shock CPR passed. |
| Progress and modes | The old default is Assisted. Both isolated profiles persisted their selected mode. Room unlocking, corrected mistakes, recorded scores, replay and reset passed. |

## Visual review and limits

English and Arabic retail-player captures were reviewed at 720p and 1080p. The review included joined Arabic glyphs, diacritics, mixed digits, room signs, the treatment and consequence screens, forearm-to-water alignment, workshop wound details, recovery position, CPR placement, and results. Screenshots and logs are in `Builds/QA/revision-final-assisted` and `Builds/QA/revision-final-realistic` in the local project.

Full completion was checked with the standalone regression driver, which supplies movement steps, aim points, hold durations, and rhythm timestamps through the runtime handlers. A timed first-time human playthrough, subjective spatial listening, and frame-by-frame review of every pose were outside this validation.

Run the Windows executable with `-fr-smoke "<new empty directory>"` and optionally `-fr-realistic`. Add `-logFile "<directory>/player.log"` for the log. A passing run prints `FIRST RESPONSE SMOKE PASSED` and exits with code 0.
