# First Response: game prompts

The prompts I gave Claude while making the First Response Unity training game, in order and copied word for word, typos included. Presentation and report prompts are left out. Dates and times are UTC.

## How we refined the prompts with Gemini

Our team used Gemini to refine the prompts before giving them to the AI that built the game. We talked the idea through with it, had it walk us through the scenarios, and had it answer the questions that were unclear to us. The goal was to give the building AI clear instructions so it did not have to guess much.

Other prompt files are in [prompts/](prompts/): the [basic plan generator prompt](prompts/basic-plan-generator-prompt.txt) and the [Codex conversation prompts](prompts/codex-prompts.md).

## Game prompts

### 1. Full specification and improvement brief

**2026-12-09, 20:12**

````text
/anthropic-skills:ponytail .use any skill i have that help with game development or token/code optimization like caveman and blender First Response — Project Context and Product Specification
Product context
First Response is an offline, first-person emergency-care training game for the University of Jeddah’s CCAI431 Mixed Reality course. It runs on Windows x86-64 and supports English and Arabic. The intended first playthrough takes about 10–15 minutes.
The project demonstrates first-person movement, camera-based object interactions, physics and collision, reusable prefabs, spatial audio, progression, and a complete training experience. It is an educational simulation rather than a substitute for certified first-aid training or emergency services.
Current product
The player starts in a training hub and visits five emergency scenarios in order. Scenarios unlock sequentially. Players can replay rooms, consult an in-game handbook, and review scores and case feedback at handover.
The game separates injury identification from treatment selection. Players then perform actions at the relevant scene objects. The guided interface shows objectives, prompts, the simulated casualty’s condition, and elapsed time. Some actions open focused views automatically. Escape returns to first person.
Current controls include WASD and mouse for movement and looking, E to interact, mouse clicks for treatment and sustained actions, Space or mouse clicks for CPR rhythm, C for simulated emergency dispatch, Tab for objectives, F for the handbook, and Escape to leave a focused view, close an overlay, or pause.
The five scenarios

1. Kitchen burn: stop the hot stove, mark an oil spill from the dry side, identify an oil burn, remove loose jewelry, operate a switchable faucet, cool the injured forearm under running water, apply a non-adherent covering, and arrange assessment.
2. Workshop bleeding: stop nearby machinery, identify severe bleeding, call for help, pick up a dressing, equip available gloves, maintain pressure, and monitor for handover. Pressure requires the dressing.
3. Restaurant choking: assess coughing, speech, and breathing, move an obstructing chair, call for help, perform context-appropriate interventions, reassess, and stop after the obstruction clears. An alternate run covers collapse and CPR.
4. Living-room casualty: recognize an unresponsive adult who is breathing normally, call for help, move a side table, position the casualty for recovery, and continue monitoring.
5. Gym cardiac arrest: recognize suspected cardiac arrest, call for help, clear loose equipment, practice CPR hand placement and rhythm, expose the chest, place AED pads manually on outlined targets, follow the analysis and shock steps, resume CPR, and hand over.

The game also includes an opening wardrobe in the hub with creator and project credits. The creator name is MOSTAFA AL-TILMISANI.
Product and technical specifications

* Engine: Unity 6000.6.10f1
* Rendering: Built-in Render Pipeline
* Platform: Windows desktop, x86-64
* Input: Keyboard and mouse
* Languages: English and Arabic, with Arabic shaping and right-to-left layout
* Offline use: All required game assets are bundled
* Characters: Textured, skinned adult models with animated poses and skin-following injury and treatment targets
* Core systems: `TrainingGame`, `TrainingPlayer`, `Station`, `ScenarioLesson`, `CasualtyCondition`, `CasualtyActor`, `CasualtyModel`, `AedTrainer`, and `CompressionRhythm`
* Scene authoring: Unity Editor builders generate the training hub, rooms, prefabs, materials, lighting, collisions, and animations
* Progression: Local save data records language, settings, room completion, and scores. Incorrect educational choices reduce the score but do not permanently block a corrected case.
* Assets: MakeHuman characters are credited as CC0. Noto Sans Arabic is credited under the SIL Open Font License. Original models, procedural effects, and generated audio are credited in the project.

Improvement brief for Claude
Please inspect the supplied Unity project and its current documentation before changing anything. Treat the implemented game and its existing medical sources as the baseline. Improve the product substantially while preserving its offline Windows delivery, bilingual support, five-room structure, and clear first-aid training purpose.
Prioritize work in this order:

1. Play experience: improve the opening, tutorials, room-to-room pacing, objective clarity, feedback, and payoff at handover. Make the player’s next useful action apparent without cluttering the screen.
2. Visual quality: raise the consistency and finish of environments, lighting, materials, characters, props, injury presentation, and animation. Check common viewpoints and contact points for clipping, floating, scale problems, or obstructed interactions.
3. Interaction quality: make actions feel connected to their physical objects and consequences. Preserve the separate identify and treatment steps, meaningful environmental safety actions, visible treatment placement, and manual CPR/AED interactions.
4. Audio and atmosphere: refine ambience, character breathing and coughing, treatment sounds, spatial mix, and transitions. Keep important breathing cues audible.
5. Accessibility and localization: verify Arabic shaping, punctuation, numerals, right-to-left alignment, wrapping, and navigation. Check both languages at common screen resolutions.
6. Stability and delivery: preserve saved progress where practical, validate the generated Unity scene, test the Windows executable, and update the user-facing documentation and asset credits for any changes.

Use original or license-compatible assets and document their source and license. Keep all required content available offline. Avoid claiming that the simulation replaces professional instruction or predicts real patient outcomes.
Acceptance criteria

* A first-time player can understand the objective and complete the five scenarios without external instructions.
* Scene interactions are discoverable and positioned at plausible objects and body locations.
* Important actions produce visible and audible feedback, with no obvious clipping, floating, blocked routes, or overlapping interface text.
* English and Arabic remain usable throughout menus, room prompts, handbook, and results.
* The Windows x86-64 build launches and the training flow can be completed offline.
* The Unity project remains editable, the scene passes validation, and asset credits match the shipped content.

The project’s existing `PROJECT_SPECIFICATION.md`, `README.md`, `MEDICAL_SOURCES.md`, `TEST_REPORT.md`, and `ASSET_CREDITS.md` provide further implementation and source details.
````

### 2. Goals, the jewelry bug, and more scenarios

**2026-12-09, 21:18**

_Context: Numbered answers to four questions from Claude: (1) the goal and deadline, (2) what already works, (3) the target hardware, (4) the biggest gap._

````text
1 deadline is in 2 days, done is a deeply immersive game with great visuals and smart game mechanics replicating The real world. 2 everything works but its simple and not impressive enough, one thing that don't work is the button that remove jewelry on room 1 (the model doesn't have any jewelry on his hand so it dose not do anything visually), 3 no need to be on a vr headset a game on windows is enough,4 i want more scenarios and better visuals
````

### 3. Start the jewelry fix

**2026-12-09, 21:20**

_Context: Step 1 of the agreed plan was the visible bracelet and ring in the kitchen._

````text
start on step 1
````

### 4. New models for the visual overhaul

**2026-12-09, 21:28**

_Context: Reply to "Do you want me to start step 2, the visual overhaul?"_

````text
yes, if possible i want new models, outside sources are allowed but cite them.
````

### 5. Realism pass

**2026-12-09, 22:21**

````text
there is things and textures that doesn't make any sense, why is the training hub floor looks like stone and not like an actual hospital floor. there are objects of no use that doesn't belong in some rooms, the extra scenarios i still can't find their room, edit the water sound and flowing water model, and breathing sounds, if possible add more realistic cuts and burns, the hand when doing cpr or applying pressure or any other scenario make it look like a real hand(i am talking about the player hand) , in short: make this game 100 times better looking and gameplay with verification after each step the final goal is something that even the government would be eager to support this project, make no mistakes and use everything in your power and capabilities. cite also the models in the game.
````

### 6. Continue the realism pass

**2026-12-10, 05:30**

````text
update me, and continue.
````

### 7. Alignment, rebuilt props, injuries and Arabic wording

**2026-12-10, 08:26**

````text
use model opusplan ,there is some alignment issues like the sink vortex, and the hive isn't masked to the body it looks floating, the medical non sticky tape doesn't wrap around the hand, recreate the stove from 0 same with medical tape or tooth paste and machines that caused the injuries, and also recreate the injuries and make sure they look like a the real injury would look like, change the translation in Arabic for more common words in Saudi dialect like شاش طبي بدل من شريط طبي غير لاصق,
````

### 8. Continue the fixes

**2026-12-10, 10:12**

````text
continue
````

### 9. Breathing, shock treatment, water sound and Arabic

**2026-12-10, 11:33**

````text
the unregular breathing sound like laughter fix that, and are u sure treating a shock is by pouring water on it? ,also the water sound in the electric injury room sounds loud and not like pouring water on a hand, switch back to the Arabic before because u didn't get the Saudi dialect right
````

## Choices I made on questions from Claude

| Date | Question | My choice |
|---|---|---|
| 2026-12-10, 05:33 | Download free CC0 sound recordings for water, breathing and coughing? | Yes, download and credit them |
| 2026-12-10, 10:22 | Merge the finished realism-pass branch into main? | Merge into main locally |

## Project follow-ups

Short messages about progress, GitHub and disk space while the game was being made.

**2026-12-10, 06:20**

````text
Start a new thread for this: u still working?
````

**2026-12-10, 10:26**

````text
can u push into my repo or make it it's own repo https://github.com/Tilmisani/First-response-training-game
````

**2026-12-10, 11:17**

````text
what is talking so long what so long?
````

**2026-12-10, 11:18**

````text
stop for now i will resume later
````

**2026-12-10, 12:07**

````text
Start a new thread for this: why is my memory storage halving by each prompt and how can i free it after i finish this project and will i lose all the context if i do?
````

**2026-12-12, 05:52**

````text
yes, and then push it to gethub
````

## Manual work I did

Work I did by hand, separate from the prompts above:

- **Cleaned up the scene:** removed objects that were not needed.
- **Tested the game:** played it and checked how it worked.
- **Adjusted placements:** repositioned objects in the scene.
