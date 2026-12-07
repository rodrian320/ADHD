# Open Tabs

Open Tabs is a Unity experience about ADHD and empathy. It includes Classroom and Homework. The current modes are Desktop and Windows PC VR through Quest Link.

## Handoff documents

- [Interaction Mapping Matrix](https://github.com/rodrian320/ADHD/blob/main/Docs/OpenTabs_Interaction_Mapping_Matrix_Clarified.docx): shared actions, controls and outcomes. VR and Desktop describe current controls; Mobile gives proposed touch controls.
- [Technical Handoff Specification](https://github.com/rodrian320/ADHD/blob/main/Docs/OpenTabs_Technical_Handoff_Specification_Reviewed.docx): setup, project structure, maintenance, builds, content changes and delivery.

Use this README to start the project. Read Technical Handoff Sections 1–3 for setup, getting started, structure and maintenance. Use Sections 4–5 for content changes and new scenarios, then Sections 6–7 for builds. Follow Section 8 before delivery. Use the Matrix for buttons, keys and hand gestures.

File paths are relative to the project folder. Document links open files on GitHub.

GitHub links require signing in with an account that has access to the private repository.

Project repository: [Open Tabs on GitHub](https://github.com/rodrian320/ADHD).

## Open and run

1. Install [Unity Hub](https://unity.com/download) and **Unity 6000.3.6f1** from the [Editor archive](https://unity.com/releases/editor/archive), then open the project root. Keep the supplied versions in `Packages/manifest.json` and `Packages/packages-lock.json`. Install [Git LFS](https://git-lfs.com/) and retrieve any LFS files and wait for import and compilation.
2. Open `Assets/Scenes/SharedSystems.unity`, or choose `Tools > Open Tabs > Scenes > Shared systems`.
3. Set `ExperienceModeController.requestedMode` to Desktop or VR. For VR, install the [Meta Horizon Link PC app](https://www.meta.com/help/quest/1517439565442928/) and connect the headset before entering Play. Follow Technical Handoff Section 1.2 or [Meta’s USB / Air Link guide](https://www.meta.com/en-gb/help/quest/509273027107091/).
4. Enter Play and choose Classroom or Homework. Check menus, sound, subtitles and the Console. Confirm one active camera and AudioListener.

The workspace tool uses SharedSystems as the Play mode entry scene. If XR startup fails, the project falls back to Desktop. Check `FallbackReason` for the cause.

VR menus use controller rays. The pen supports both controllers and tracked hands. Pen interaction is optional. See the Matrix for controls and Technical Handoff Section 1.4 for a short introduction.

P opens the developer panel in the Editor and Development Builds. It provides chapter jumps, event replay and quiz skipping. Check the normal scenario path after using these shortcuts.

## Project layout

| Location | Contents |
| --- | --- |
| `Assets/Scenes` | SharedSystems, Classroom and Homework. |
| `Assets/Scripts/Runtime` | Session, flow, input, UI, interaction and scenario code. |
| `Assets/Scripts/Editor` | Scene workspace and Windows build tools. |
| `Assets/Resources` | Shared and Classroom content assets; Homework content is in the `Homework` subfolder. |
| `Assets/Sequences` / `Assets/Audio` | Timeline sequences, dialogue and sound. |
| `Assets/Shaders` | Project shaders. |
| `Tools` | Source text, audio mappings and reusable content tools. |

`ExperienceSceneBootstrap` loads Classroom and Homework additively and resolves cross-scene links. Both environments stay in memory. Use this build scene order: **SharedSystems, Classroom, Homework**.

Technical Handoff Section 2 describes the code folders and scenario flows. [Tools/README.md](https://github.com/rodrian320/ADHD/blob/main/Tools/README.md) explains the retained source materials and tools.

## Make changes

- Follow `.editorconfig`. Move assets with their `.meta` files and preserve script identities.
- Keep object registry indices, stored field paths and serialized enum values stable. Technical Handoff Section 3 explains these reference rules.
- Edit reply content in ScriptableObjects. Choice conversations support **2–4 replies**; a fifth needs validator and UI changes. Follow Section 4 for reply editing and Section 5 for a new scenario.
- Keep temporary checks and caches outside the repository. Retain asset licenses and `Assets/StreamingAssets/ThirdPartyNotices`.

## Build

1. Stop Play mode and save the intended changes.
2. Choose a Windows build from the menu below.
3. Check the build log and adjacent `.build.json` report. Confirm success and zero errors.
4. Launch the build and check both scenarios. Deliver the full output folder.

| Target | Unity menu | Output |
| --- | --- | --- |
| Desktop | `Tools > Open Tabs > Build > Windows Desktop` | `Builds/Desktop/OpenTabs.exe` |
| PC VR | `Tools > Open Tabs > Build > Windows PC VR` | `Builds/PCVR/OpenTabs-VR.exe` |

Batch-mode entry points are `OpenTabsReleaseBuild.PC` and `OpenTabsReleaseBuild.PCVR`. See Technical Handoff Section 6 for Desktop builds and Section 7 for PC VR and standalone Quest 2 builds.

PC VR runs on Windows through Quest Link. Section 1.2 covers the Meta Horizon Link PC app, USB and Air Link connections, and OpenXR setup. Section 7.1 covers PC VR builds and launch checks. Standalone Quest 2 uses an Android APK; configuration and device validation remain delivery tasks. Follow Sections 7.2–7.4 for those steps, including links to Unity Android setup, Meta device setup and the Android Platform-Tools download. Mobile remains a proposed adaptation and requires implementation and device validation.

## Check and deliver

Use Technical Handoff Section 8.2 for the release checklist. Check compilation, references, both scenarios, pause, restart and the supported inputs. Record simulated and physical-device results separately.

The project includes Windows Desktop and PC VR build scripts. Validate each target platform before delivery. Standalone Quest 2 requires Android configuration and headset validation. See Section 8.1 for current build status and Section 8.4 for the handoff package.
