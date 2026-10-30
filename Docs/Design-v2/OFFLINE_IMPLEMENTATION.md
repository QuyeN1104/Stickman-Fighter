# Offline implementation contract

UI approval: the user explicitly approved the reviewed offline screens and continuing their underlying milestones on 2026-10-30. Advanced editing, local 1v1 and online remain deferred. The review scene remains a presentation reference; production work lives under `Assets/StickFighter`.

## Boundaries

- Unity 6000.3.16f1; legacy Rigidbody2D/HingeJoint2D. No package upgrades. Existing prototype and unrelated local deletions remain untouched.
- Runtime data, physical actuation, contact resolution and presentation are separate. Active articulated bodies receive bounded forces/torques. Position/rotation writes are reserved for creation/reset.
- One gym, assisted physical fighters, two move slots, Training and Vs Computer. No accounts, network, progression, monetization or Advanced editor execution.
- A compiled candidate is not a validated release. Unity tests and scripted playtests require a separate explicit request. Device model, Android version, build-tool availability and measured performance remain pending.

## Rig and move format

`fighter-v1` has pelvis, torso, head, upper/lower arms, thighs/shins and feet. Twelve parent-relative angle channels: Spine, Neck, Left/Right Shoulder, Elbow, Hip, Knee and Ankle. World +Y is up, +X is right. Positive angles rotate counterclockwise; rest offsets are zero. Facing mirrors pose targets, not active body transforms.

At spawn relative to pelvis: shoulder (0,1.1), neck (0,1.22), head centre (0,1.55); right elbow (.22,.55), wrist (.34,.05), knee (.15,-.65), ankle (.20,-1.30). Left points mirror X. Feet extend .22 to the right in the right-facing rest pose. Lengths stay fixed.

Version-1 JSON stores a bounded name/GUID, rig, duration, trusted Punch/Kick category, joint tracks and sorted time/angle keys. Hold/Linear/Smooth interpolation uses the same evaluator in the editor and fighter. Angles do not wrap through 360 degrees. Validation rejects unsupported versions, nonfinite/out-of-range values and oversized/ambiguous tracks. Executing a move always clones and validates it first.

Damage and active windows come from trusted attack profiles, never editable JSON damage fields. Only the correct attack limb can deal damage during its active window. Contact must be with another fighter, within range, and not previously hit by that attack. KO cancels input/damage; reset clears attack identity, health, velocity, contacts and effects.

## Ownership and lifecycle

- The editor owns a mutable draft, bounded snapshot history and a dirty flag. Physical Test receives an immutable clone; preview never produces contact events.
- The local move store owns versioned bounded JSON, temporary writes and backups. A failed save cannot report success or silently erase an unreadable original. Two equipped IDs resolve to validated moves, falling back to built-in templates with a visible warning.
- Match states are inactive, running, paused and ended. All player and AI actions pass through the same fighter commands. Pausing/focus loss cancels held input. Resume requires deliberate navigation.
- Presentation consumes select/save/equip/jump/land/swing/hit/KO/result events. It never decides damage. One music owner, bounded SFX voices/effects, persisted Master/Music/SFX/Mute and optional Shake (off initially).

## Validation gates

G1 (60-second stand, movement, 10 punches/kicks/contacts/resets), G2 (edit/save/reload/equip/Test round trip), G3 (complete audio/VFX), device input/performance and APK install/update evidence are **not run**. Written tests and compilation do not satisfy them. M9/M10 cannot be marked complete without execution evidence.

Physics API references consulted: Unity 6000.3 [HingeJoint2D](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/HingeJoint2D.html), [Rigidbody2D.AddForce](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Rigidbody2D.AddForce.html) and [Rigidbody2D.AddTorque](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Rigidbody2D.AddTorque.html). Actuation values remain provisional until the user authorizes playtesting.

## Milestone ledger

| Milestone | Implementation / evidence |
| --- | --- |
| M0 | Contract, approval and asset manifest recorded; responsive Android scope clarified. Baseline APK blocked: Android Build Support absent; representative device unspecified |
| M1 | Isolated 13-body/12-hinge assisted rig, gait/jump, torque/force bounds and explicit invalid-motion fault recovery implemented; G1 not run |
| M2 | Versioned validated move data, shared interpolation, immutable attack snapshot, trusted profiles, limb/range/window filters, per-attack contact dedup and HP/KO implemented; contact integration not run |
| M3 | Real Simple selection/rotation/IK, previous pose/reach marker, up to 16 poses, timing/interpolation, playback/scrub and cloned Training Test implemented; G2 not run |
| M4 | Bounded undo/redo, atomic save/backup recovery, rename-as-copy, paged/filterable actual local library and A/B equip implemented; Android storage/restart evidence pending |
| M5 | Shared-command computer opponent, match HP/KO, victory/loss, rematch and cleanup implemented; five-match gate not run |
| M6 | Approved navigation, unsaved prompts, multipointer movement, keyboard, focus/pause, landscape/safe-area fit and settings connected; actual device interactions pending |
| M7 | 16 original short cues plus two loops, explicit reuse aliases, event wiring and persisted mix/mute implemented; candidate audio, listening/mix checks pending |
| M8 | Bounded impact/puff/arc/tint, previous-pose/reach/selection feedback, reduced motion and default-off shake implemented; readability/pause/device gate pending |
| M9 | Compilation, scene authoring, standalone C# rule assertions and source audio checks passed. Unity tests/playtests, G1–G3, usability and device evidence not run |
| M10 | Guide and credits prepared. APK blocked by missing Android module; install/update, video and validated handover pending |

The schedule remains approximately four weeks for the complete bounded offline version; two weeks remains the editor/physics checkpoint. See [schedule](TWO_WEEK_SCHEDULE.md).

Delivered code is an unvalidated candidate, not completed acceptance. See [validation ledger](OFFLINE_VALIDATION.md), [asset manifest](ASSET_MANIFEST.md) and [operating guide](../../Assets/StickFighter/README.md). Existing API 25/ARM64 settings exclude older/32-bit Android devices; responsive layout does not imply universal device compatibility.
