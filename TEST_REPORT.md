# Validation and testing

**26 November 2026** · Unity 6000.6.10f1 · Windows x86-64 · Built-in Render Pipeline

## Unity Editor

- Runtime and Editor scripts compiled. Scene generation created **33 signs and 52 active interaction stations**, plus the alternate choking CPR station.
- Scene validation passed. Checks cover the player rig, six arrival anchors, five door-prefab triggers and hinges, indexed room links, Animator controllers, spatial audio bindings, AED and faucet links, renderer materials, missing scripts and localization keys.
- The extracted source ZIP was imported and validated in a clean Unity batch session, which exited with code 0. Both submission archives passed ZIP integrity checks.
- Unity's Windows build report returned **Succeeded**. The build contains the executable, UnityPlayer, Mono runtime, managed assemblies and game data.

## Standalone automation

The executable was run at **1280 × 720** and from the extracted release ZIP at **1920 × 1080**. The checks use the runtime camera ray, CharacterController, door trigger and normal interaction handlers. The driver moves between reachable station viewpoints and supplies held-button durations and CPR tap times. The test uses a separate save directory.

| Coverage | Observed result |
| --- | --- |
| Player and door | Camera ray selected the door instance, hinge opened, the player crossed its trigger and entered the kitchen, and the kitchen wall blocked the controller. |
| Kitchen | Incorrect option feedback, retry, faucet particles and playing source, sustained cooling, a picked-up rigidbody covering, assessment and handover passed. |
| Workshop | Immediate direct pressure before placing the call, monitoring and handover passed. |
| Restaurant | Rejected early thrust, five back blows, reassessment, clearance after three thrusts, and blocking further blows passed. On replay, the alternate unresponsive branch blocked further thrusts, accepted CPR and reached handover. |
| Living room | Early dispatch, responsiveness and breathing, inappropriate CPR feedback, Animator entry into Recovery, monitoring and handover passed. |
| Gym | Prompt CPR before AED pickup, slow and target cadence calculation, pad requirements, analysis and clearance interlocks, shock and CPR resumption passed. |
| Progression | Initial room lock, each unlock, penalty for a corrected mistake, best-score persistence, final report, replay and reset passed. |
| Settings and localization | New save exposed language selection. English and Arabic menu transitions, settings persisted on closing Settings, and mixed-direction numerals retained digit order. The translation table has 198 unique three-column entries. A glyph audit found all inspected English and ICU-reordered Arabic characters in the Noto font. |

## Visual review and scope

Actual standalone screenshots were inspected for the English menu and ending, Arabic menu and kitchen HUD, the running-water exercise, and the recovery-position pose. The Arabic HUD was rechecked after switching to the bundled presentation-glyph atlas. Captures and player logs are under `Builds/QA/atlas-720` and `Builds/QA/atlas-1080` in the local workspace.

Runtime checks verified spatial source configuration and playback state. Subjective spatial listening, timing a first-time player against the 10–15 minute target, and visual review of every possible English and Arabic screen state were outside the completed test coverage. Classroom assessment and the student's demonstration remain separate.

To reproduce the standalone test, launch with `-fr-smoke "<new empty output directory>"`. Add `-logFile "<output directory>/player.log"` to capture logs. Completion prints `FIRST RESPONSE SMOKE PASSED` and exits with code 0.
