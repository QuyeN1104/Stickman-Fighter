# Stick Fighter — UI approval gallery

These are stills rendered from the native Unity uGUI screens, not image-only mockups. All 18 states are available in the isolated [UIReview scene](../../Assets/UIReview/Scenes/UIReview.unity). Use Unity 6000.3.16f1. See the [review guide](../../Assets/UIReview/README.md) for hierarchy, authoring tools and scope.

**Approval status: pending.** Gameplay, AI, save/load, audio, camera effects and networking remain unconnected. Controls and values are presentation samples. The Advanced editor is a visual proposal for later implementation, not a completed move-authoring engine.

## Main flow

| Screen | Preview | Presentation path |
| --- | --- | --- |
| Home | [Open full screen](Home.png) | Fight / Create / My Moves / Training / Settings |
| Fight modes | [Open full screen](FightModes.png) | Vs Computer review; local/online coming later |
| Create a move | [Open full screen](Templates.png) | Punch/kick template or blank Advanced view |
| Simple editor | [Open full screen](SimpleEditor.png) | StykAnimate-style artboard, explicit joints, Properties and pose strip |
| Advanced editor | [Open full screen](AdvancedEditor.png) | Same joint workspace with bottom track timeline |
| My Moves | [Open full screen](Library.png) | Sample cards, filters, details and A/B loadout |
| Training | [Open full screen](Training.png) | Static dummy scene, pressed-state controls and Edit |
| Battle | [Open full screen](Battle.png) | Sample HUD, timer, fighters and result previews |
| Settings | [Open full screen](Settings.png) | Local UI-only audio/comfort controls |

![Home](Home.png)

![Simple editor](SimpleEditor.png)

![Battle](Battle.png)

## Match and dialog states

| State | Preview | Meaning |
| --- | --- | --- |
| Match ready | [Open full screen](Ready.png) | Sample matchup, no countdown or simulation |
| Pause | [Open full screen](Pause.png) | Resume/settings/home presentation |
| Victory | [Open full screen](Results.png) | Sample win result and rematch/edit navigation |
| Defeat | [Open full screen](Defeat.png) | Sample loss result and rematch/edit navigation |
| Save name | [Open full screen](SaveDialog.png) | Editable mock name; no file is written |
| Unsaved changes | [Open full screen](UnsavedDialog.png) | Example leave-editor confirmation |
| Save error | [Open full screen](SaveError.png) | Example recoverable error; no save was attempted |
| Empty move library | [Open full screen](EmptyLibrary.png) | First-move CTA and sample-library navigation |
| Unavailable mode | [Open full screen](Unavailable.png) | Honest placeholder for local/online |

![Settings](Settings.png)

![Victory](Results.png)

## Review notes

The style follows the [vibrant design system](../ui-concepts/DESIGN.md), using aqua/teal environments, navy characters/text, yellow primary actions, coral opponents and quiet white/mist editor surfaces. The current concept images remain the art-direction references; these are native UI implementations for layout approval.

The editor revision follows the attached StykAnimate screenshot and [reference joint-selection source](https://github.com/filippocalippo/StykAnimate-App/blob/def97214c2b491fbce82647f625a73f78416c6d8/src/canvas-interactions.mjs). All 11 illustrated handles are visible, with distinct root and selected states. Selecting a handle or thumbnail updates mock UI selection only. Pose manipulation, timeline evaluation and playback remain unconnected pending approval.

Screen capture was performed in Edit Mode without starting Play Mode or running Unity tests. Compilation and static asset checks are recorded separately from functional testing. Interactive navigation, touch-device behavior and performance remain untested.

Please review layout, hierarchy, colors, labels and the visible states before approving connection to the underlying game systems. Approval is governed by [AGENTS.md](../../AGENTS.md).
