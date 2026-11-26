# Four-person technical walkthrough

These are suggested demonstration responsibilities.

## Member 1 — Environment and lighting

Show the reception, five entrance signs and distinct interiors. Open the Training scene and select a ceiling light, floor collider and kitchen water emitter. Explain that `GameBuilder` owns the reserved generated root and `Rooms` populates room shells and furnishing. Each room has its own use of materials, furniture and spatial lighting. 
   
**How do you regenerate without duplicating objects?** The builder finds the reserved root, replaces it and saves the same scene. Place custom scene roots alongside it and keep edits to generated objects in the generator.

## Member 2 — Player, physics and prefabs

Open the first door with E, then walk through its trigger. Aim the reticle at the stove and take the burn covering. Show the CharacterController, central physics ray, door trigger collider, hinge, rigidbody equipment and spatial audio components. `Station` describes an interaction and `TrainingGame` dispatches it.
   
**How is movement prevented in menus?** Player input and movement are called during the Play screen. Modal screens release the cursor, and opening one cancels a hold action.

## Member 3 — UI, localization, audio and persistence

Open Settings and switch between Arabic and English. Demonstrate the mirrored HUD, Arabic signs and handbook. Open the faucet and move around it to demonstrate positional audio. Complete a room and reopen the game to show stored progress.
   
**How do Arabic and mixed text display?** The UTF-8 table stores logical text. Windows ICU joins Arabic letters and applies bidirectional ordering per wrapped line. The HUD draws those presentation glyphs from a Noto Sans Arabic atlas. The UI mirrors its placement and alignment based on language.

## Member 4 — Animator, emergency flow, CPR and AED

Open the Animator window for the casualty controller and show how the `Pose` integer selects an animation. Compare the workshop arm-protecting posture, restaurant distress, living-room breathing and side-lying transition. Demonstrate the Gym rhythm meter, AED pad targets, analysis interlock, clearance, shock and CPR resumption.
   
**What independently learned feature is used?** The attempt model is a C# finite state machine. `CasualtyActor` synchronizes that state with Animator poses and an intervention trigger. The same state informs feedback and treatment availability.
   
**What does the rhythm exercise measure?** It estimates cadence from recent intervals. The device lesson models AED prompts and sequencing. 

[Unity Animator parameters](https://docs.unity3d.com/6000.0/Documentation/Manual/AnimationParameters.html) · [Unity Animator transitions](https://docs.unity3d.com/6000.0/Documentation/Manual/class-Transition.html) · [Unity AudioSource API](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/AudioSource.html)
