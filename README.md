# First Response — Emergency Training Simulator

**المستجيب الأول — محاكي التدريب على الإسعافات الأولية**  
University of Jeddah · CCAI431 Mixed Reality · Windows x86-64

## Play

Extract the entire Windows archive to a folder. Run `FirstResponse.exe` with its sibling data and runtime files in place. Choose English or Arabic at first launch, then enter the training hub. Only the kitchen is initially available. In the hub, interact with a doorway and walk through it. Each room ends at the handover tablet and unlocks the next room. Use Level Selection for replay or Continue Training for the first unfinished scenario. The final report shows the best score for each room.

Windows 10 version 1903 or later or Windows 11 provides ICU for Arabic display. The application runs offline.

| Control | Action |
| --- | --- |
| WASD / mouse | Move / look |
| E | Interact with the targeted object |
| Left mouse button | Treat or hold for a sustained action |
| Space or left mouse button | Tap in time during CPR practice |
| C | Activate simulated emergency dispatch in applicable rooms |
| Tab | Objectives and selected equipment |
| F | First aid handbook |
| Esc | Pause or return from an overlay |

The current objective is a hint. You can take urgent actions as soon as you recognize the need. Aim at the teal markers to identify stations. Open the handbook during training to review the longer guidance. Use Settings to adjust sound, mouse sensitivity, language or reset progress. Progress is saved locally when handing over a case.

## Open or build the project

Use Unity Hub to open the extracted project folder in Unity **6000.6.10f1** with Windows Standalone support. Open `Assets/FirstResponse/Generated/Training.unity` and press Play. The Built-in Render Pipeline uses packaged Unity modules.

- **First Response → Generate Game** regenerates the reserved scene root and generated assets. Keep hand-authored scene work in separate roots.
- **First Response → Validate Game** checks the generated scene, material, script, and reference setup.
- **First Response → Build Windows** validates and builds to `Builds/Windows/FirstResponse.exe`.

See [medical sources](MEDICAL_SOURCES.md), [testing](TEST_REPORT.md), and the [team guide](TEAM_TECHNICAL_GUIDE.md).
