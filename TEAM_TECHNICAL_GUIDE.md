# Four-person technical walkthrough

These are suggested demonstration roles.

## 1. Environment, models, and lighting

Show the hub and room finishes. Explain how the Editor builder recreates the reserved root and binds the colliders, lights, signs, and action points. Each textured adult uses a MakeHuman Game Engine rig in an FBX export. `RoomFinishes` adds material textures, fixtures, and room-specific props.

## 2. Player, interaction, and physics

Aim at a real object, press E, and walk through a door trigger. Show the CharacterController, camera ray, door prefab, rigidbody pickup, faucet and treatment view. Demonstrate how a contact-following station stays with the wrist or injury as the rig moves. Show a room hazard, such as repositioning the chair before treating the choking casualty. Aim at the physical AED power and shock buttons in the treatment close-up.

## 3. UI, Arabic, accessibility, and persistence

Switch languages, distinguish the identification and treatment windows, and show the visual consequence preview. UI Toolkit Advanced Text Generator shapes logical Arabic with Noto Sans Arabic. The world signs use a shared offscreen UI panel. Show how the handbook scrolls and how language preferences and scores persist. Timing and deterioration are simulated.

## 4. Casualty behavior, timing, and CPR

Show the Animator states and how `CasualtyModel` transfers authored limb directions to the skin rig. Demonstrate the kitchen forearm alignment and water contact test, or direct pressure in the workshop. In the gym, place the virtual hands on the lower sternum, follow the metronome, then pick up and aim each pad at the outlined bare-skin location. Explain the analysis and shock interlocks, then resume compressions in the same view. Demonstrate the final professional handover. The input tests placement and timing.
