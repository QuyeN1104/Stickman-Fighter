# Offline candidate validation ledger

Date: 2026-10-30. Editor: 6000.3.16f1. Scene: `Assets/StickFighter/Scenes/OfflineGame.unity`.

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

## Tests written, not run

- MoveRuntimeTests: five synchronized template poses, interpolation boundaries, no angular wrap, missing-track fallback, invalid values/IDs and trusted profiles.
- MoveStoreTests: round trip, equipped IDs, corrupt-primary backup recovery, failed writes, missing bindings and oversized JSON.
- MovePoseMathTests: fixed lengths, reachable/unreachable two-bone IK and forward kick direction.
- CombatRulesTests: active windows, correct limb, living actors, range, finite inputs, one hit per victim and per-attack reset.
- PhysicalFighterTests: 13 bodies/12 hinges, mirrored rest pose, invalid-motion recovery, cancellation and reset velocities.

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
