# Project specification

First Response is an offline Unity desktop first-aid simulation for the University of Jeddah CCAI431 Mixed Reality project. It uses a keyboard, mouse and first-person camera. A first playthrough is designed for approximately 10–15 minutes. The project uses Unity 6000.6.10f1 and its Built-in Render Pipeline.

## Content and progression

1. **Kitchen** — isolate a hot stove, mark the spill from the dry side, identify an oil burn, remove loose jewelry, operate the sink, cool the injury, use a non-adherent cover and arrange assessment.
2. **Workshop** — stop nearby machinery, identify severe bleeding, activate dispatch, pick up the dressing, equip available gloves and maintain pressure without delay. Monitor for professional handover.
3. **Restaurant** — assess coughing, speech and breathing, activate dispatch, move the obstructing chair, deliver contextual interventions and reassess. Stop interventions after clearance and monitor.
4. **Living room** — recognize a normally breathing unresponsive adult, activate dispatch, move the side table, position for recovery and continue checking breathing.
5. **Gym** — recognize suspected arrest, activate dispatch, practice compression rhythm, clear loose equipment, prepare the chest and manually apply AED pads, follow analysis and shock prompts, resume CPR and hand over.

The hub has a reception area and five scripted entrances. Rooms unlock in order. Players may revisit complete cases, review the handbook at any time and reset records through a confirmation screen. The score starts from critical objectives completed and deducts six points per incorrect educational choice, capped at 36 points. Mistakes do not gate progression after correction. The guided flow shows the current objective, elapsed time, and observed casualty condition. `TrainingGame.Hint` names the next physical station by following the first open objective through the same `Attempt.Block` interlocks that gate the action, and the HUD marks it on screen or at the screen edge. Room ambience fades in after each transition and ducks while the player listens for breathing. The gym casualty gives occasional agonal gasps until compressions begin. Physical hazards gate the specific action they affect. Delays are reported separately from the score. Emergency contact, treatment duration and results are simulated.

## Architecture

- `TrainingPlayer` uses a CharacterController and a camera-centred physics ray. `Station` owns feedback, reusable trigger doors, pickup references, particle control and spatial cues.
- `TrainingGame` connects player actions to UI and scenario state. `ScenarioLesson` separates recognition from treatment. `CasualtyCondition` holds time and observable signs. `AedTrainer` and `CompressionRhythm` manage device phases and compression timing.
- `CasualtyActor` maps patient state to an Animator, and `CasualtyModel` applies the posed controls to textured skinned adults. Skin-surface bindings keep the wound, treatment stations and AED targets aligned through pose transitions. Cooling progresses only when the injured skin meets the water.
- `TrainingInterface` uses UI Toolkit for responsive, mirrored screens. `Localization` reads the bilingual key table. `TrainingTypography` and `SignAtlas` render logical Arabic with the Advanced Text Generator and Noto Sans Arabic.
- `TrainingProgress` writes completion, scores, recorded actions and preferences to an atomic local JSON save.
- `GameBuilder`, `Rooms` and `CasualtyBuilder` create the hub, seven rooms, prefabs, materials, lights, locomotion, colliders and Animator assets. The single training scene places rooms in separate enclosed volumes reached through the hub doors.
- `StandaloneVerification` drives real physics raycasts and the same interaction handlers with a separate QA save directory.
