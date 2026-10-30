# Offline implementation contract

UI approval: the user explicitly approved the reviewed offline screens and continuing their underlying milestones on 2026-10-30. Advanced editing, local 1v1 and online remain deferred. Runtime code lives under `Assets/StickFighter`, and gameplay now runs on the existing `Assets/UIReview/Scenes/UIReview.unity` Canvas. There is no automatic Play redirect; the separate OfflineGame scene is archived and excluded from build entries.

## Boundaries

- Unity 6000.3.16f1; offline gameplay now reuses the existing StickmanPrototype single Rigidbody2D/capsule and procedural visual controller at the user's explicit request. No package upgrades or source-scene replacements.
- The original controller owns movement/jump/turning/foot placement. A small offline adapter owns move snapshots, hit sensing, HP and feedback. Visual transform posing is retained from the user's controller; the earlier articulated force/torque experiment is unused.
- One gym, assisted physical fighters, two move slots, Training and Vs Computer. No accounts, network, progression, monetization or Advanced editor execution.
- A compiled candidate is not a validated release. Unity tests and scripted playtests require a separate explicit request. Device model, Android version, build-tool availability and measured performance remain pending.

## Rig and move format

`fighter-v1` remains the editor/save reference skeleton, with twelve parent-relative angle channels: Spine, Neck, Left/Right Shoulder, Elbow, Hip, Knee and Ankle. World +Y is up, +X is right. Positive angles rotate counterclockwise; rest offsets are zero. At runtime these angles are retargeted to the existing prototype visual joints; its original controller owns facing and root physics. This supersedes the prior 13-body gameplay-rig choice.

At spawn relative to pelvis: shoulder (0,1.1), neck (0,1.22), head centre (0,1.55); right elbow (.22,.55), wrist (.34,.05), knee (.15,-.65), ankle (.20,-1.30). Left points mirror X. Feet extend .22 to the right in the right-facing rest pose. Lengths stay fixed.

Version-1 JSON stores a bounded name/GUID, rig, duration, trusted Punch/Kick category, joint tracks and sorted time/angle keys. Hold/Linear/Smooth interpolation uses the same evaluator in the editor and fighter. Angles do not wrap through 360 degrees. Validation rejects unsupported versions, nonfinite/out-of-range values and oversized/ambiguous tracks. Executing a move always clones and validates it first.

Damage and active windows come from trusted attack profiles, never editable JSON damage fields. Only the correct attack limb can deal damage during its active window. Contact must be with another fighter, within range, and not previously hit by that attack. KO cancels input/damage; reset clears attack identity, health, velocity, contacts and effects.

## Ownership and lifecycle

- The editor owns a mutable draft, bounded snapshot history and a dirty flag. Physical Test receives an immutable clone; preview never produces contact events.
- The local move store owns versioned bounded JSON, temporary writes and backups. A failed save cannot report success or silently erase an unreadable original. Two equipped IDs resolve to validated moves, falling back to built-in templates with a visible warning.
- Match states are inactive, running, paused and ended. All player and AI actions pass through the same fighter commands. Pausing/focus loss cancels held input. Resume requires deliberate navigation.
- Presentation consumes select/save/equip/jump/land/swing/hit/KO/result events. It never decides damage. One music owner, bounded SFX voices/effects, persisted Master/Music/SFX/Mute and optional Shake (off initially).

## Validation gates

The user explicitly authorized Unity tests and offline gameplay checks. All 44 EditMode tests pass, including responsive-layout and reversible Edit Mode preview coverage. Scripted Play Mode checks cover movement/jump/release, actual joint raycasts and dragging, IK/timing, undo/redo, save/equip/reload/Test, one UI owner, a 60-second stand, ten punches/kicks/resets, five AI matches, edited-kick contact damage, audio controls and feedback cleanup. See the [validation ledger](OFFLINE_VALIDATION.md) for exact evidence and limits. Android packaging is deferred by user request. Device performance, physical touch routing, listening review and usability evidence are still required before claiming a validated release.

Physics API references consulted: Unity 6000.3 [HingeJoint2D](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/HingeJoint2D.html), [Rigidbody2D.AddForce](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Rigidbody2D.AddForce.html) and [Rigidbody2D.AddTorque](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Rigidbody2D.AddTorque.html). Actuation values remain provisional until the user authorizes playtesting.

## Milestone ledger

| Milestone | Implementation / evidence |
| --- | --- |
| M0 | Contract, approval, asset manifest and responsive Android scope recorded. Baseline APK deferred with SDK work; representative device unspecified |
| M1 | Original controller/tuning retained; standing, both movement directions/stopping, jumping and repeated attacks/resets pass in Editor; physical-device edge cases pending |
| M2 | Shared validated move runtime/contact rules implemented; rule tests and actual combat/edited-kick damage pass; KO disables both actors |
| M3 | Simple selection/rotation/IK/timing/history/Test implemented; actual handle raycast, tap/drag, unreachable IK, timing validation and snapshot-return checks pass; tool highlighting corrected |
| M4 | Persistence/library/loadout implemented; EditMode backup/write-failure/reload rules and runtime save/equip/reload pass using disposable storage; Android restart/update pending |
| M5 | Five actual AI matches pass (three wins, two losses), including KO attack rejection, results and rematch; navigation cleanup passes |
| M6 | Implemented. Responsive layout now previews in Edit Mode; disable/save/Play restore authored state and temporary graphics are excluded from saves. One Canvas, 15 runtime checks and 20 acknowledged press/release cycles pass. Physical-device routing/safe areas remain unverified |
| M7 | Implemented. All 16 cues/two loops load; settings, mute, pause and real-event playback checks pass. Source audio review covers all 18 WAVs; conservative all-slider source peak bound is 0.848. Actual gameplay audio/video and a labeled listening sequence are prepared; subjective/device approval remains open |
| M8 | Implemented. Real misses/hits emit the correct events; pause/reset/focus cleanup passes. Notifications occupy the footer clear of combat buttons. Pooled effects, muted visual feedback and comfort controls are verified; physical-display/human readability review remains open |
| M9 | 44 EditMode tests, 15 smoke checks, 20 release cycles and real feedback lifecycle checks pass. Ten-minute Editor mixed-session run completed with 593 ownership/pool audits and successful final data reload; Editor timing targets were not met in the throttled session; device performance, physical touch and three unfamiliar-user playtests remain open |
| M10 | Editor review handover includes guide, examples, credits, actual edit/save/equip/Training/AI win/rematch video with Unity audio, and listening material. Review archive includes integrity checks and per-file hashes. SDK/APK/install/update remain deferred at the user's explicit request; this is not an Android release |

The schedule remains approximately four weeks for the complete bounded offline version; two weeks remains the editor/physics checkpoint. See [schedule](TWO_WEEK_SCHEDULE.md).

Delivered code is an unvalidated candidate, not completed acceptance. See [validation ledger](OFFLINE_VALIDATION.md), [asset manifest](ASSET_MANIFEST.md) and [operating guide](../../Assets/StickFighter/README.md). Existing API 25/ARM64 settings exclude older/32-bit Android devices; responsive layout does not imply universal device compatibility.

Latest M6–M10 evidence and downloadable review artifacts: [review index](../../output/m6-m10/README.md). Remaining human review uses [USER_PLAYTEST.md](USER_PLAYTEST.md).
