# Vbone Anatomy Lab for Meta Quest 3

## Run on the headset

With Developer Mode and USB debugging enabled on your Quest, connect the headset by USB and approve its USB debugging prompt. Install the APK with `adb install -r Vbone_Quest3.apk` when Android platform tools are available. Open **Vbone Anatomy Lab** from **Unknown Sources** in the headset's app library. This is a standalone Android prototype.

## Open and edit in Unity

Add this extracted folder through Unity Hub, using Unity **6000.0.58f2** with Android Build Support, Android SDK & NDK Tools and OpenJDK. Open `Assets/VboneQuest.unity`, select Android in Build Profiles and use **Vbone > Build Quest APK**.

- XR Interaction Toolkit 3.0.8 drives both controller rays and XRGrabInteractable rotation.
- OpenXR 1.15.1 uses Android Meta Quest Support, the Meta Quest Touch Plus controller profile, and the Oculus Touch fallback profile.
- The Android build targets ARM64, IL2CPP and Vulkan.
- The XR Origin, camera and controller rays, XR Interaction Manager, and XR Event System are saved in the scene. Select them in the Hierarchy to edit them before Play.
- Expand **Vbone Quest Lab** to edit the room, specimen transforms, grab settings, and world-space welcome panel. Specimen meshes and shared materials are in `Assets/LabAssets`.
- `QuestLab.cs` controls the Explore, Practice quiz, and Data & access screens after entry. `LabSession.cs` contains the quiz logic.

## Try the two scenarios

1. Face the console in a comfortable seated position. Point either controller and press its trigger to click **Enter lab**. Aim at a specimen, hold the grip and turn your wrist while the bone stays at its station. Use **Open information**, **Ask simulated assistant** and **Reset orientation**.
2. Go to **Practice quiz**. Choose **Ulna** twice for the first question. The first error only shows simple feedback. The second shows a reason and uncertainty. Try **Accept comparison** or **Modify specimen**, then return to the same question. Test **Reject and mute** by repeating the mistake again. Correct answers are Radius, Ulna and Humerus. Continue to see the first-try score.
3. Under **Data & access** you can increase text size and opt into or delete the locally saved latest score. Attempts and flags are held in the current app session. The simulated assistant uses local rules.

The bone meshes are procedural teaching silhouettes. They need course review before use as anatomical references. Disclose Codex assistance with the scene, XR integration, interface, and quiz rules in the course report.
