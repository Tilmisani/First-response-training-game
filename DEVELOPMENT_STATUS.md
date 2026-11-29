# Classroom-demo release checkpoint

The updated Unity scene and Windows player are ready for classroom use. The five guided scenarios, alternate choking collapse, Arabic and English interface, and manual AED workflow are covered in `TEST_REPORT.md`.

The editable scene is `Assets/FirstResponse/Generated/Training.unity`. Rebuild in Unity 6000.6.10f1 using First Response > Generate Game, Validate Game and Build Windows. The executable is `Builds/Windows/FirstResponse.exe`. The Windows and Unity source archives sit one directory above the project.

The working repository contains the release implementation and the previous playable commit `7ed2891`. If development resumes after a usage reset, start here and use the validation command in the test report. Runtime captures and isolated save data are under `Builds/QA`. The previous release archives are kept under `Builds/QA/previous-release`.
