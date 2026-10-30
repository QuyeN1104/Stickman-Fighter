# Offline candidate validation ledger

Date: 2026-10-30. Editor: 6000.3.16f1. Current game scene: `Assets/UIReview/Scenes/UIReview.unity`. The separate OfflineGame scene and earlier entry-point choices below are historical, superseded by the consolidation described next.

## Current scene consolidation

The separate OfflineGame scene was initially introduced to isolate runtime implementation from the UI mockup. Its forced Play entry and duplicated Canvas setup made the project workflow confusing. Different Canvas render/scaling settings and unfilled margins exposed the previous UI image underneath. The old menu also had no always-active background-clearing camera, so a stale previous frame was a further risk in those unfilled areas.

Gameplay is now configured directly on the existing UI Canvas. All 18 screen prefab instances and existing Home overrides are retained. The mock review controller is disabled; review links defer to the gameplay controller, including screens activated after startup. The one Canvas uses Screen Space Overlay, Expand scaling at 1600×900, safe-area fitting and an opaque stretched viewport backdrop. The original UI camera clears only background, while the arena camera renders to the gameplay viewport texture.

The forced Play start scene is cleared; Play uses the open scene setup. UIReview is first in the persisted build scene list, existing prototype/Sample entries are retained, and OfflineGame is excluded. The old candidate file is retained as an archive; no new scene or duplicate Canvas is generated. Reconnecting gameplay edits the existing hierarchy in place. The destructive mockup-regeneration command is guarded.

Compilation and non-Unity serialized/prefab checks are recorded below. Edit Mode layout stills at 1600×900 and 2340×1080 are under `output/ui-consolidation/`; they are authoring renders, not gameplay or performance evidence. Unity tests and assistant-driven Play Mode checks remain **not run**. User-started Play sessions were stopped only to permit safe authoring.

Current static results: one game Canvas with disabled mock navigation, opaque stretched viewport, UI scene first in Build Settings, all 18 existing screen instances, ten aspect/safe-area fit calculations, seventy prefab binding paths and ten unchanged original prototype motion methods passed. Existing Home overrides and the user's extra prototype build-list row were retained in the working tree and excluded from the fix commit. Unrelated font changes remain unstaged.

## Checks executed

| Check | Result / limits |
| --- | --- |
| Editor script compilation | Passed with zero reported errors/warnings after integration; no test execution |
| Isolated scene authoring | Saved in Edit Mode; no Start/Update gameplay invoked, no simulation |
| Pure C# contact-rule harness | 11 assertions passed by compiling CombatRules.cs and Tools/OfflineRulesCheck.cs with Mono, outside Unity |
| Generated WAV source checks | 18 assets: mono, 16-bit, 22050 Hz, sample counts, source peak bounds and endpoint silence checked; no listening |
| Scoped whitespace | Required before commits; only owned changes staged |
| Android module availability | AndroidPlayer module absent; only LinuxStandaloneSupport found |

The Editor was already in Play Mode when work resumed. That existing session was stopped for Edit Mode authoring; it was not started or used as a test by this work.

## Player/pose control entry-point fix

After the user reported nonresponsive player and pose controls, inspection found `StickmanPrototype` and the presentation-only `UIReview` loaded together, with no Play start-scene configured. That setup runs the static review callbacks rather than the offline controller. The new game had been left disconnected from the normal Play workflow.

`OfflinePlayEntry` now defaults an unset Play entry to `OfflineGame`, and the scene builder restores that entry after generation. Explicit menus switch between the offline game and the active scene. The existing open/unsaved scenes and build profiles were preserved. The current Editor was configured in Edit Mode; gameplay was not started.

Compilation passed with zero reported errors/warnings. `python3 Tools/check_offline_bindings.py` passed 70 checks against actual serialized scene button, handle, slider and hierarchy paths outside Unity. These static checks do not establish that physical controls or dragging work at runtime; Unity interactive validation remains not run under the project rule.

API reference consulted: [Unity 6000.3 EditorSceneManager.playModeStartScene](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/SceneManagement.EditorSceneManager-playModeStartScene.html).

## Prototype reuse and overlapping-UI correction

The user subsequently requested retaining the existing StickmanPrototype controller. Offline gameplay now uses an owned prefab extracted from that scene, with one Rigidbody2D/capsule and the existing speed/jump settings. `StickmanController` retains its original physics, turning, foot-placement and procedural animation methods; hosted input and optional authored-angle playback are integration additions. Its standalone HUD is suppressed only on the offline prefab. Source scene layout, tuning and controls are preserved; the previously untracked source scene/material are now versioned for reproducible prefab refreshes.

`OfflineSceneIsolation` is wired onto the offline root. It temporarily disables roots in foreign prototype/review scenes (recognized by path or controller components), suppressing their duplicate canvases, event systems, cameras and input. Newly loaded additive legacy scenes are handled too; runtime unload restores original active roots, while application shutdown leaves restoration to Unity. This addresses actual overlapping scene ownership beyond merely selecting a Play start scene. Background artwork was inspected and contains no embedded UI.

Static evidence: `Tools/check_prototype_reuse.py` passed ten unchanged original motion-method comparisons, original prefab tuning, single-body controller reuse and isolation wiring. The offline scene has one serialized Canvas; the fighter prefab has one Rigidbody2D and no hinges. Seventy serialized UI binding checks passed outside Unity. NUnit tests for native-template detection and prefab/scene ownership were written but not run. Interactive movement, custom retargeting, hit sensing and absence of overlap in Play Mode remain **not run**.

New kick templates match the prototype's 0.70-second duration. Existing 0.80-second saved moves remain valid authored data. Editor reference proportions and runtime prototype proportions differ; authored angles are retargeted, not a promise of pixel-identical silhouettes. The StykAnimate handle-selection/rotation/IK reference remains in use: [reference source](https://github.com/filippocalippo/StykAnimate-App/blob/def97214c2b491fbce82647f625a73f78416c6d8/src/canvas-interactions.mjs). No reference implementation was copied.

Automatic approval review rejected deleting the previous articulated rig and its tests as potentially breaking existing code beyond the requested scope. Those files remain untouched and unused by offline gameplay; no deletion workaround was attempted.

## Tests written, not run

- MoveRuntimeTests: five synchronized template poses, interpolation boundaries, no angular wrap, missing-track fallback, invalid values/IDs and trusted profiles.
- MoveStoreTests: round trip, equipped IDs, corrupt-primary backup recovery, failed writes, missing bindings and oversized JSON.
- MovePoseMathTests: fixed lengths, reachable/unreachable two-bone IK and forward kick direction.
- CombatRulesTests: active windows, correct limb, living actors, range, finite inputs, one hit per victim and per-attack reset.
- PhysicalFighterTests: retained tests for the unused articulated experiment; these do not validate the currently selected prototype-based offline actor.
- OfflinePrefabTests: original single-body controller, hosted input/no standalone Canvas, native tuning and one Canvas plus isolation in the offline scene.

Run these only after an explicit user request, as required by AGENTS.md. Their existence and compilation do not establish a pass.

## Remaining release gates

| Gate | Required evidence | State |
| --- | --- | --- |
| G1 physical baseline | 60-second stand, movement/stop both directions, 10 punches/kicks, contacts/resets; no instability or fault recovery | Not run |
| G2 editor round trip | Select/rotate/IK, timing/preview, save/reload/equip/Test; snapshot isolation and unsaved prompts | Not run |
| Match loop | Five short AI matches including victory/loss, KO damage cancellation, rematch and navigation cleanup | Not run |
| Data safety | Actual Android atomic replacement, failed storage write, backup recovery, restart/update preservation | Not run |
| Audio/VFX | Every real event cue/effect, no whiff hit effects, no spam, mix/headroom/seams, mute, pause/focus, shake off | Not run |
| Android interaction | Representative phone/tablet/foldable/aspect-ratio/safe-area cases, multipointer cancellation and keyboard/back behavior | Not run |
| Performance | Named device/OS/build, ten-minute mixed session, provisional 60fps/p95≤20ms/p99≤33.3ms, active stalls≤100ms | Not run |
| Build and installation | Android support+SDK/NDK/JDK, APK, clean install, update, source/build identity and video | Blocked by missing Android module and pending validation |
| Usability | Three unfamiliar testers complete create/save/equip/fight; assistance and failures recorded | Not run |

The user requested responsive layouts across Android devices. The candidate fits safe areas and landscape aspect ratios; no universal compatibility/performance claim is made. Existing API 25 minimum and ARM64-only settings exclude older/32-bit devices. No project settings were changed.

Current operating guide: [Assets/StickFighter/README.md](../../Assets/StickFighter/README.md). Required scope remains in [the schedule](TWO_WEEK_SCHEDULE.md). M9 and M10 stay open until the missing tools and execution evidence exist.
