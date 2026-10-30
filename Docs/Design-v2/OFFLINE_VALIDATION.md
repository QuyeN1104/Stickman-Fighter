# Offline candidate validation ledger

Date: 2026-10-30. Unity: 6000.3.16f1 on Linux. Scene: `Assets/UIReview/Scenes/UIReview.unity`.

The user explicitly requested Unity tests and offline gameplay checks during this session. This authorizes the checks recorded here; AGENTS.md still requires an explicit request for future test sessions. Android SDK work and packaging are deferred at the user's subsequent request.

## Executed checks

| Check | Result and evidence |
| --- | --- |
| EditMode suite | **37 passed, 0 failed, 0 skipped**. [Full results](../../output/offline-validation/editmode-results.json). Covers move evaluation/validation, pose math, save/backup/failure rules, combat rules, prefab/scene ownership and three drag-cancellation regressions. Four retained tests concern the unused articulated experiment; they do not validate the selected prototype actor. |
| Runtime UI ownership | One active Canvas with the prototype and UI scenes open together. [Actual Home frame](../../output/offline-validation/Home-rendered.png) shows one correctly scaled menu. |
| Runtime smoke checks | Passed movement in both directions, stopping and jumping through actual held-control handlers; cancel releases movement; pause releases jump; resume restores time; joint raycast reaches the actual handle; tap leaves pose unchanged; dragging changes pose; unreachable IK keeps fixed lengths; valid/invalid timing input preserves a valid timeline; undo/redo restores pose and dirty state; immutable Test snapshot/return preserves draft; unsaved prompt; save/equip/reload; match actor count, rematch/reset and exit cleanup. [Results](../../output/offline-validation/gameplay-results.json). |
| Save isolation | Smoke checks use a unique temporary directory and do not overwrite existing player moves/loadouts. Test artifacts retain the temporary path. These are Editor filesystem checks, not Android storage evidence. |
| Audio/VFX resources | 16 non-null cue clips, both music loops, nine AudioSources (one music plus eight SFX) and eight pooled LineRenderers loaded in Play Mode. [Result](../../output/offline-validation/feedback-assets.json). This does not establish subjective sound quality. |
| Edited move contact | A kick whose strike hip angle changed from 90° to 91° ran through authored retargeting and dealt 18 actual contact damage to the Training dummy. [Result](../../output/offline-validation/authored-hit.json). |
| Feedback behavior | Volume bounds and local settings storage, immediate mute with visible impact, actual cue-source playback, paused-hit suppression, bounded pools under repeated hits, shake-off and cleanup passed. Original audio preferences restored. [Results](../../output/offline-validation/feedback-results.json). |
| Static checks | Single Canvas/opaque backdrop/canonical build entry, 18 screen instances, ten aspect/safe-area calculations, 70 UI bindings and ten unchanged original prototype motion methods passed outside Unity. |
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
