# First Response — Emergency Training Simulator

**المستجيب الأول — محاكي التدريب على الإسعافات الأولية**  
University of Jeddah · CCAI431 Mixed Reality · Windows x86-64

## Play

Extract the entire Windows archive to a folder. Run `FirstResponse.exe` with its sibling data and runtime files in place. Choose English or Arabic at first launch, then enter the training hub. Only the kitchen is initially available. In the hub, interact with a doorway and walk through it. Each room ends at the handover tablet and unlocks the next room. Use Level Selection for replay or Continue Training for the first unfinished scenario. A first-visit hub tutorial explains movement and doors. A small teal **Next** marker frames the object that advances the current objective, or points to it from the screen edge. Each room opens with a short title card naming the first step. Completed objectives show a brief confirmation with a tone, and corrections use an amber accent with a soft caution tone. The handover report shows the score, a rating, objectives completed, corrections, best-score status, and a **Next room** button. The final report shows the best score for each room.

The application runs offline on the Windows x86-64 versions supported by Unity 6000.6. Arabic shaping is bundled through Unity UI Toolkit and Noto Sans Arabic.

| Control | Action |
| --- | --- |
| WASD / mouse | Move / look |
| E | Interact with the targeted object |
| Left mouse button | Perform a treatment, hold for sustained care, or pick up and place AED pads in the close-up |
| Space or left mouse button | Tap in time during CPR practice |
| C | Activate simulated emergency dispatch in applicable rooms |
| Tab | Objectives and selected equipment |
| F | First aid handbook |
| Esc | Leave a treatment view, return from an overlay, or pause |

The guided simulation shows objectives, context-sensitive prompts, the casualty’s simulated condition, and elapsed time. Use the room’s physical safety controls to isolate hazards and clear space for treatment. You can call for help and take available urgent actions immediately. Identify the condition, choose treatment in the following window, then perform it at the physical action point. Breathing checks, wound care and CPR open their close-ups automatically. When the AED is brought to the casualty, prepare the chest and place each pad on an open outline. The kneeling view stays in place through AED use and resumed CPR. Open the handbook during training to review the longer guidance. Use Settings to adjust sound, mouse sensitivity, language or reset progress. Progress is saved locally when handing over a case.

## Open or build the project

Use Unity Hub to open the extracted project folder in Unity **6000.6.10f1** with Windows Standalone support. Open `Assets/FirstResponse/Generated/Training.unity` and press Play. The Built-in Render Pipeline uses packaged Unity modules. The game includes imported FBX models and their textures. Blender is only needed to regenerate the model source assets.

- **First Response → Generate Game** regenerates the reserved scene root and generated assets. Keep hand-authored scene work in separate roots.
- **First Response → Validate Game** checks the generated scene, material, script, and reference setup.
- **First Response → Build Windows** validates and builds to `Builds/Windows/FirstResponse.exe`.

See [medical sources](MEDICAL_SOURCES.md), [testing](TEST_REPORT.md), and the [team guide](TEAM_TECHNICAL_GUIDE.md).
