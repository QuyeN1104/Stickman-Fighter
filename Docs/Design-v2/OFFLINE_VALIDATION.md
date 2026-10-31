# Offline candidate validation ledger

Date: 2026-10-30. Unity: 6000.3.16f1 on Linux. Scene: `Assets/UIReview/Scenes/UIReview.unity`.

The user explicitly requested Unity tests and offline gameplay checks during this session. This authorizes the checks recorded here; AGENTS.md still requires an explicit request for future test sessions. Android SDK work and packaging are deferred at the user's subsequent request.

## Executed checks

| Check | Result and evidence |
| --- | --- |
| EditMode suite | **44 passed, 0 failed, 0 skipped**. [Latest results](../../output/m6-m10/editmode-results.json). Covers move evaluation/validation, pose math, save/backup/failure rules, combat rules, prefab/scene ownership and three drag-cancellation regressions. Four retained tests concern the unused articulated experiment; they do not validate the selected prototype actor. |
| Runtime UI ownership | One active Canvas with the prototype and UI scenes open together. [Actual Home frame](../../output/offline-validation/Home-rendered.png) shows one correctly scaled menu. |
| Runtime smoke checks | Passed movement in both directions, stopping and jumping through actual held-control handlers; cancel releases movement; pause releases jump; resume restores time; joint raycast reaches the actual handle; tap leaves pose unchanged; dragging changes pose; unreachable IK keeps fixed lengths; valid/invalid timing input preserves a valid timeline; undo/redo restores pose and dirty state; immutable Test snapshot/return preserves draft; unsaved prompt; save/equip/reload; match actor count, rematch/reset and exit cleanup. [Results](../../output/offline-validation/gameplay-results.json). |
| Save isolation | Smoke checks use a unique temporary directory and do not overwrite existing player moves/loadouts. Test artifacts retain the temporary path. These are Editor filesystem checks, not Android storage evidence. |
| Audio/VFX resources | 16 non-null cue clips, both music loops, nine AudioSources (one music plus eight SFX) and eight pooled LineRenderers loaded in Play Mode. [Result](../../output/offline-validation/feedback-assets.json). This does not establish subjective sound quality. |
| Edited move contact | A kick whose strike hip angle changed from 90° to 91° ran through authored retargeting and dealt 18 actual contact damage to the Training dummy. [Result](../../output/offline-validation/authored-hit.json). |
| Feedback behavior | Volume bounds and local settings storage, immediate mute with visible impact, actual cue-source playback, paused-hit suppression, bounded pools under repeated hits, shake-off and cleanup passed. Original audio preferences restored. [Results](../../output/offline-validation/feedback-results.json). |
| Edit Mode preview | Automatic fitting is active without Play; disable restores the authored rectangles/backgrounds. A temporary save copy excludes preview graphics, preserves the original scene bytes and leaves the scene clean. [Save-copy result](../../output/m6-m10/preview-save-copy.json). |
| Current runtime checks | Fifteen checks include footer notifications staying clear of combat buttons. Twenty alternating touch-release cycles pass after native input acknowledgement and actual deceleration steps. [Smoke checks](../../output/m6-m10/gameplay-results.json), [release records](../../output/m6-m10/control-release.jsonl). |
| Real feedback lifecycle | A miss produces one swing/no contact; an edited kick produces one impact and 18 damage. Pause stops damage/audio; reset clears effects and health; focus return requires deliberate resume. [Results](../../output/m6-m10/feedback-lifecycle.jsonl). |
| Demonstration | Actual edited move save/equip/Training contact, AI victory and rematch recorded with Unity AudioRenderer output. Five-fps automated Editor capture is review footage, not a frame-rate benchmark. [Media report](../../output/m6-m10/demo-review.json). |
| Static checks | Single Canvas/opaque backdrop/canonical build entry, 18 screen instances, fifteen aspect/safe-area calculations, 70 UI bindings and ten unchanged original prototype motion methods passed outside Unity. |
| Script compilation | Passed after each runtime fix; no current compile errors reported. One compile-status connection dropped during domain reload; the subsequent completed suite establishes successful compilation. |

A first extended test attempt overlapped Play Mode and was discarded as a runner error. It is not counted as a pass. The corrected EditMode run completed synchronously before the later owned gameplay sessions. A camera-only capture omitted the overlay UI; `Home-rendered.png` comes from the actual rendered frame.

## Fixes found through checks

- Second-pointer input previously left another pose drag active. The shared drag handler now ends that gesture and ignores the competing start. A second real touchscreen contact outside handles is also detected; disable/cancel releases once. Three NUnit regressions pass.
- Tool highlights previously stayed on Select while Rotate/IK was active, and an opened move retained an obsolete reach warning. Highlights now follow the actual tool and opening refreshes its hint.
- The first real AI match exposed a post-KO command leak: the surviving actor could accept another direct attack. KO now disables both fighters. Reset/rematch restores control through the existing lifecycle. The extended run verifies that both actors reject post-KO attacks.

## Extended gameplay check

`Tools/verify_offline_matches.cs` checks a 60-second simulated standing interval, ten punches, ten kicks and ten resets, then five actual AI matches with win/loss, post-KO attack rejection and rematch. It uses normal game commands and physics, not assigned damage. **Passed:** 60-second simulated stand, ten punches, ten kicks, ten resets and five completed AI matches (three victories, two defeats), including post-KO attack rejection and rematches. [Full result](../../output/offline-validation/match-results.jsonl). Editor timing is not a mobile performance measurement.

## Remaining acceptance

| Gate | Required evidence still outside the smoke checks |
| --- | --- |
| Full physical/input coverage | Repeated jump/landing/contact edge cases and real keyboard/gamepad/multitouch device routing; bounded runtime sessions do not prove all edge cases |
| Editor coverage | Scrub/play and multipointer behavior on actual touch hardware; editor reference proportions differ from runtime retargeting |
| Audio/VFX review | Listening/mix/headroom/loop seams, every real event and comfort setting, pause/focus cleanup and readability across displays |
| Android storage/lifecycle | Atomic replacement/recovery, restart/update preservation, actual background/resume and Back-key interaction |
| Performance | Named phone/OS/build; ten-minute mixed session; provisional 60 fps, p95 ≤20 ms, p99 ≤33.3 ms, no active-play stalls >100 ms after warm-up |
| Usability | Three unfamiliar testers complete create/save/equip/fight; assistance and failures recorded |
| Packaging/handover | APK, clean install/update and demonstration video; deferred with SDK work at the user's request |

The [acceptance checklist](ACCEPTANCE_CHECKLIST.md) supplies reproducible manual procedures. The [player guide](PLAY_GUIDE.md) and [asset credits](ASSET_MANIFEST.md) are prepared. Existing API 25/ARM64 settings exclude older/32-bit devices; responsive layout does not imply universal compatibility.

The standalone verification tools are opt-in and require an explicitly authorized, owned Play session. Do not run them automatically during import, Play entry or build. M9 remains partially complete until remaining acceptance evidence exists; M10 packaging is deferred, not completed.

## M6–M10 continuation

See [the review index](../../output/m6-m10/README.md). The original simulator movement-stop report was reproduced in an Editor callback before the controller had consumed release; render-time waits could finish while physics was still processing the previous command. The repeated-release fixture now waits for zero native input and completed physics deceleration. Twenty cycles stop at zero velocity; original controller code is unchanged. Relevant references: Unity 6000.3 [Time.fixedTime](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Time-fixedTime.html) and the Unity skill's `references/legacy-2d-physics.md`.

Two demonstration attempts were discarded: one had headless focus suspension; another attacked before approaching, so the prototype's intended grounded-kick movement lock prevented Training contact. The corrected recorder simulates focus only within its owned capture, approaches before attacking and restores preferences. The successful media report requires save, equip, real Training contact, match result, rematch reset and non-silent opening audio. No damage was assigned for the demonstration.

Android SDK/APK work remains explicitly deferred. The source listening sequence and conservative peak bound are automated evidence, not subjective listening approval. Three-user usability and physical-device acceptance still require the [human review protocol](USER_PLAYTEST.md).

The ten-minute mixed Editor session completed in 600.24 seconds, with 594 frame samples, 593 ownership/pool audits and a successful saved-loadout reload. [Summary](../../output/m6-m10/soak-summary.json), [raw data](../../output/m6-m10/soak-frames.csv). The throttled Editor did not meet provisional frame-time targets; these results do not close the Android performance gate.

## Simulator Edit Mode preview fix (2026-10-31)

The reported session loaded StickmanPrototype and UIReview, with one active Canvas; the archived OfflineGame scene was not loaded. The preview previously rewrote RectTransforms on every Editor update, outside the simulator's render timing. It now fits in `Canvas.preWillRenderCanvases`, uses the simulator-aware `UnityEngine.Device.Screen` values, and skips geometry writes when viewport, safe area and parent size are unchanged. Temporary empty dimensions are ignored. Initial enable and scene save request one repaint; no continuous Editor update callback remains.

Unity's [6000.3 simulator source](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.3/Modules/DeviceSimulatorEditor/SimulatorWindow.cs) applies screen changes during repaint before rendering; [Device.Screen](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.3/Runtime/Export/Device/Screen.cs) reads the simulation shim.

Compilation and static scene ownership/safe-area checks passed. All five focused `UiPreviewTests` passed under the user's existing explicit test authorization, including unchanged geometry, resize, empty safe area and preview restoration. Source scenes, user prefab overrides and gameplay logic were preserved. Continuous visual switching/rotation in the Simulator and physical-device behavior remain unverified; the previously packaged review archive predates this fix.

## Responsive facing fix (2026-10-31)

The native `AnimatePose` facing gate required velocity to agree with input, a preparation threshold, grounded/landing conditions, a narrow step phase and low knee angles. This could discard a short reverse-direction press or defer it through multiple gait cycles. Facing now follows the current nonzero direction on the next animation update through the original pose-preserving `ChangeFacing` method. Active attacks still protect their facing; a held direction is consumed once that attack ends. Rigidbody acceleration, speed, collisions, jump and foot-placement solvers are unchanged. Braking/reversing physical momentum is still governed by the original acceleration, independently from facing.

`FacingResponseTests` adds eight cases for both directions on ground/in air, old velocity/mid-stride state, attack protection and subsequent held-direction turn, neutral/dead-zone input and repeated-direction pose stability. Tests are written, not executed in the current user-owned Play session. `check_prototype_reuse.py` passes: nine original methods unchanged and the remainder of `AnimatePose` identical except the explicitly approved turn-gate replacement. All 70 UI binding checks and scoped whitespace checks pass. Runtime import remains deferred until Play ends to avoid the previously observed hot-reload failure; physical-device responsiveness remains unverified. Reference consulted: the Unity physics skill's `references/legacy-2d-physics.md` and Unity 6000.3 [Rigidbody2D.linearVelocity](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Rigidbody2D-linearVelocity.html).

## Incomplete attack/profile crash fix

The two reported `PrototypeFighter.LateUpdate` lines dereferenced `profile.ActiveStart`. `AttackProfile` is a non-serializable runtime object while the move document is serializable, explaining how a script reload can leave an attack with no profile. Attack and queued-move state are now explicitly transient. Disabling a fighter cancels both states and removes its native attack subscription; enabling reacquires required components and binds once. An incomplete attack is canceled before pose/contact/profile evaluation. Cancellation clears profile/timers and tolerates an uninitialized controller. Save data and trusted damage values are unchanged.

Compilation completed without errors; the loaded type exposes the new disable lifecycle and marks its attack field non-serialized. Four `PrototypeAttackLifecycleTests` compile and cover orphan-state cancellation without healing, disable/queue cleanup, rebinding once after event loss, and disable before initialization. They were not executed in the user-owned Play session. Controller-preservation and 70 UI-binding static checks passed. Restart the previously broken Play session once before reviewing normal combat. This fixes the fighter attack boundary; it does not claim complete hot-reload recovery for the UI, audio or every runtime event owner. See Unity's [serialization documentation](https://docs.unity3d.com/6000.3/Documentation/Manual/script-serialization.html).
