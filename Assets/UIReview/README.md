# Stick Fighter UI review

This is an isolated presentation layer for approval. It contains native uGUI prefabs, a review scene and Edit Mode authoring tools. It does not connect to the current prototype or implement combat, AI, networking, move evaluation, persistence, audio playback or real settings.

For the approved game's player controls and real pose editing, use `Assets/StickFighter/Scenes/OfflineGame.unity`. The Editor now defaults Play to that scene; **Tools > Stick Fighter > Offline > Use offline game for Play** restores it. **Use active scene for Play** deliberately runs this mockup instead when visual review is needed.

## Review the screens

- Open [the screenshot gallery](../../output/ui-review/README.md) for all 18 rendered screens/states.
- Open `Assets/UIReview/Scenes/UIReview.unity` in Unity 6000.3.16f1 to inspect the native hierarchy.
- Screen prefabs live in `Assets/UIReview/Prefabs/`. The scene starts with Home visible; other screens remain available under `UI Review Canvas / Safe Area / Design Frame`.
- The scene is not added to the project's build profiles. Existing gameplay scenes and scripts are untouched by this UI change.

Buttons are wired for presentation-only navigation. Library filtering/card selection, name entry, settings sliders/toggles and pressed states are UI demonstrations. Save/equip show mock navigation or confirmation only. Pose controls, playback, movement and attacks have no underlying feature behavior. Values are sample data. Local 1v1 and Online lead to a coming-later dialog.

The UI controller uses in-memory view history. Settings changes last only for the current scene instance and have no audio/camera/game effect. Back returns through review history; Home clears it. Modals block clicks to the screen beneath them.

## Regenerate assets

Use **Tools > Stick Fighter > UI Review > Build review assets** in Edit Mode. Save/discard any edits to the existing UIReview scene first. This regenerates only this review's prefabs/scene and keeps other open scenes intact. Do not rebuild after manually editing a generated prefab unless replacing those edits is intended.

Use **Tools > Stick Fighter > UI Review > Capture stills in Edit Mode** to render the native UI to `output/ui-review/`. This authoring operation renders stills without entering Play Mode or simulating gameplay. It overwrites this review's screenshots.

## Visual assets

The palette and layout rules follow [DESIGN.md](../../output/ui-concepts/DESIGN.md). A shared gym backdrop, rounded UI sprites, native stickman illustrations, Lilita One display lettering and the existing Liberation Sans TMP font are reused throughout. See [art credits](Art/CREDITS.md).

The authored design frame is 1600 × 900. A CanvasScaler and presentation-only safe-area component preserve its aspect and fit inside device safe areas. Actual device interaction and layout validation remain pending; these are not mobile-performance results.

The two move editors now follow the user-provided StykAnimate reference: white artboard, floating tools, right-side Properties and a docked bottom timeline with the mode switch and playback. Eleven explicit illustrated joint handles use coral disks/navy outlines, a yellow root and a larger selected ring. Their native UI callbacks only preview selection/parent labels; they do not rotate, drag, solve IK, evaluate a move or update physics. Sample angles remain labeled as samples. Use **Tools > Stick Fighter > UI Review > Refresh editor screens** to re-author just these two prefabs.

## Approval boundary and checks

The user explicitly approved these offline UI screens on 2026-10-30 and authorized their underlying logic. Production implementation lives separately under `Assets/StickFighter`; this scene remains the presentation reference. Full Advanced editing, local 1v1 and online are outside the approved offline milestone scope. See [implementation status](../../Docs/Design-v2/OFFLINE_IMPLEMENTATION.md).

The code was compiled in the existing Editor and screenshots were rendered/reviewed in Edit Mode. No Unity tests, scripted playtests or new Play Mode session were run. The pre-existing prototype Play Mode session was stopped to permit safe Edit Mode authoring. Interactive behavior and device performance have not been executed or measured.
