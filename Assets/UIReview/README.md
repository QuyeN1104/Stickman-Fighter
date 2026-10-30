# Game UI scene

`Scenes/UIReview.unity` is now the game's existing UI and gameplay entry. The historical name remains so references and your screen edits stay intact. Runtime code and the reused prototype fighter prefab live under `Assets/StickFighter`.

Open this UI scene and press **Play**. `StickmanPrototype` can remain open for editing/reference; its standalone roots are suspended while the UI scene owns gameplay. There is no automatic switch to `OfflineGame.unity`. **Tools > Stick Fighter > Offline > Use open scenes for Play** clears a manually selected start scene.

The UI scene is first in Build Settings. The old separate OfflineGame scene remains an unused archive and is excluded from that list. To run the original prototype alone, close the UI scene and use the open-scene Play setup.

## One UI owner and sizing

The original Canvas and all 18 screen prefab instances are reused. `OfflineGameController` owns navigation, editor/library bindings and gameplay HUDs. The old presentation controller is disabled; `UiReviewLink` exposes its destination to the gameplay controller and does not register a second mock navigation callback.

The Canvas is Screen Space Overlay, with a 1600×900 reference and Expand scaling. A fixed-aspect design frame fits device safe areas. A stretched, opaque background fills the full viewport outside the frame; those margins never reveal another UI. The original UI camera clears the background only. The arena camera renders its world into the Training/Battle texture, rather than drawing another UI over the screen.

Gameplay behavior, controls and save/feedback limitations are documented in the [operating guide](../StickFighter/README.md). Advanced editing, local 1v1 and online remain deferred.

## Authoring

- **Tools > Stick Fighter > Offline > Connect gameplay to existing UI scene** updates integration in place, preserving the existing screen hierarchy and overrides.
- **Refresh fighter from StickmanPrototype** updates the reused fighter prefab from your source scene.
- **UI Review > Refresh editor screens** updates the Simple/Advanced screen prefabs only.
- The old **Build review assets** command refuses to overwrite the integrated game scene with the earlier mockup.
- **Capture stills in Edit Mode** renders an isolated scene copy without Play Mode or physics. Historical screen concepts are in [the gallery](../../output/ui-review/README.md); the consolidation layout stills are in [the current layout review](../../output/ui-consolidation/README.md).

Visual rules remain in [DESIGN.md](../../output/ui-concepts/DESIGN.md); see [art credits](Art/CREDITS.md). StykAnimate remains the joint-handle and editor-layout reference; no reference source code was incorporated.

Compilation and static checks do not establish interactive correctness. No Unity tests or assistant-driven Play Mode session were run for this consolidation; device layout/input and gameplay validation remain pending.
