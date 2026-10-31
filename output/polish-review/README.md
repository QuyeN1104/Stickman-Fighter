# Professional polish — visual approval

These are actual Unity uGUI authoring renders and editable proposal prefabs, not images of working new gameplay. They keep the existing palette and fighter/controller identity. The new environment is an original generated background asset. Main-game scene/prefabs and gameplay logic have not been replaced.

## Review the screens

- [Simple move editor](SimpleEditor.png): cleaner document bar, readable selection, onion pose, complete pose actions and phase cards.
- [Advanced move editor](AdvancedEditor.png): the same workspace with joint channels, visible playhead, selected track and 48-unit key targets. Only three channels are shown in this short dock; full scrolling/grouping is a later implementation step.
- [Battle and impact treatment](Battle.png): warm sunset gym, cool structural depth, grounded shadows, directional impact illustration, health echo and quiet control dock.
- [Wide phone with cutout insets](Battle-wide.png), 2340×1080 with a 96/30/24/0 safe-area inset.
- [Tablet editor](SimpleEditor-tablet.png), 1600×1200.

Open `Assets/UIReview/Polish/{SimpleEditor,AdvancedEditor,Battle}.prefab` in Prefab Mode to inspect the authoring hierarchy. Rebuild/capture through **Tools > Stick Fighter > UI Review > Build polish proposal**. It creates an isolated preview scene and closes it after rendering; it does not add a build scene. Prefer running authoring commands in Edit Mode: recompilation during an active Play session can leave the current game with stale transient references.

## Research and next implementation

See [the research and implementation sequence](../../Docs/Design-v2/PROFESSIONAL_POLISH.md) and [pinned repository metadata](reference-revisions.json). The references are [StykAnimate](https://github.com/filippocalippo/StykAnimate-App/tree/def97214c2b491fbce82647f625a73f78416c6d8), [hitstop](https://github.com/wrwcmaster/hitstop/tree/a0eff0a19a714b32c386d7b0e13ff3bdb82880d1), [Unity Alien Fighting Game](https://github.com/maclo4/Unity-Alien-Fighting-Game/tree/d0c16aaa7152c51aeb5f4bf59a4aab30e4e9c738), and [Simple2DParallax](https://github.com/m039/Simple2DParallax/tree/43d7e9f9a24ebb5e85ad1bb9245e4ca2ab0209de). No reference source or artwork was incorporated.

After approval: complete the editor tools and Advanced timeline over the existing move model, verify pose playback, align the arena art with world collision/floor/shadows, implement bounded impact presentation, audition audio, then run approved regression/device/usability checks. The new arena is a single plate; parallax is planned, not implemented. The still impact is a composition sample, not an animated or contact-driven effect.

## Scoped visual assessment

Subjective 1–5 scores, comparing the earlier authored UI frames (`output/ui-review/AdvancedEditor.png`, `output/responsive-ui/wide-phone/Battle.png`) with this proposal. These scores do not rate runtime correctness or release readiness.

| Axis | Earlier authored UI | Proposal | Evidence / remaining limit |
| --- | --- | --- | --- |
| Palette discipline | 4 | 4 | Brand colors preserved; natural warm light adds environmental neutrals |
| Style consistency | 3 | 3 | Flat stick fighters against a more grounded environment; this 2.5D direction needs approval |
| 2D depth/grounding | 2 | 4 | Material/light separation and contact shadows; no new live lighting |
| Fighter silhouette | 4 | 4 | Familiar navy/coral figures remain clear at review scale |
| UI hierarchy | 3 | 4 | Larger keys, readable bars, no development badges, consistent document controls |
| Static feedback visibility | 2 | 3 | Contact burst/echo shown; timing, sound and motion still require implementation |

The first capture was revised: corrected the joint-color legend and move caption, changed the Advanced dock to three 48-unit rows instead of five cramped rows, enlarged Copy/Paste, and retained Delete plus selected-pose hold time. Wide-phone inspection also caught independently anchored fighters drifting away from the impact art; the sparring exchange now shares one responsive parent, and key targets have no decorative shadows. Final PNGs reflect those passes. The full dynamic visual-scorecard Play gate is deferred with the new logic; UI-first approval takes precedence. Built-in rendering is retained; the skill's 3D/URP lighting recipe was not applied.

## Validation

- Unity 6000.3.16f1 compilation succeeded.
- `python3 Tools/check_polish_review.py`: verifies three proposal prefabs have no StickFighter gameplay scripts, all buttons are at least 48 units, all five captures have expected dimensions, and no proposal was added to Build Settings.
- Original game static checks: canonical scene ownership, 70 UI bindings, original controller movement/animation methods and prefab tuning.
- No new gameplay tests, audio audition, phone performance claim or Android SDK/APK work in this visual pass.

Recompilation exposed stale transient arrays/profile references in the user-owned running Play session (`GameFeedback.Update` and `PrototypeFighter.LateUpdate`). The session was not restarted without permission. This is a known Editor hot-reload limitation, not evidence of a clean runtime console; restart permission was requested. Proper hot-reload recovery remains a follow-up ahead of behavior expansion.

Approval requested: the new editor tool/timeline layout, grounded sunset-gym direction and impact/HUD treatment. [AGENTS.md](../../AGENTS.md) requires: “Do not implement or connect the underlying gameplay, combat, persistence, AI, networking, or other feature logic until the user explicitly approves the relevant UI.” Existing UI approval does not cover this expanded editor scope.
