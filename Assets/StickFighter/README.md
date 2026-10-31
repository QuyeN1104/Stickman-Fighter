# Offline game candidate

Use the existing `Assets/UIReview/Scenes/UIReview.unity` scene for the game. Press **Play** with that scene open. The retired StickmanPrototype scene has been removed; the game instantiates its reusable fighter prefab directly. Play uses your open scene setup, with no automatic redirect to a separate scene. **Tools > Stick Fighter > Offline > Use open scenes for Play** clears any explicit start override.

Gameplay is attached to the original UI Canvas, preserving its existing screen prefab instances and edits. One overlay Canvas uses a 1600×900 reference, Expand scaling and safe-area fitting. The active screen background fills the complete viewport, including cutout insets. Screen roots fill the safe area; edge/center anchors place controls while preserving text and character proportions. The old mock controller is disabled; existing links route through the gameplay controller. Original prototype controls are still reused through the fighter prefab, without loading a separate prototype scene.

The UI scene is first in Build Settings; other existing entries are preserved. **Tools > Stick Fighter > Offline > Connect gameplay to existing UI scene** updates integration in place, without recreating the UI hierarchy. `Assets/StickFighter/Scenes/OfflineGame.unity` remains an archived candidate; it is not launched or included in the build list. The old mockup-rebuild command refuses to replace the integrated game scene.

## Existing prototype controller

Offline gameplay instantiates `Content/PrototypeFighter.prefab`, originally extracted from the retired `StickmanPrototype` scene and now the fighter's authoring source. It reuses `Assets/Scripts/StickmanController.cs`: the same single Rigidbody2D/capsule, speed 6, jump speed 11, acceleration/deceleration, variable-height jump/coyote/buffer logic, turning, foot planting and procedural punch/kick animations. The offline prefab sets `externalControl`: the player retains the original InputAction keyboard/gamepad move/jump bindings, touch commands are merged alongside them, and no second Punch Canvas/EventSystem is generated. The AI receives command input only.

`PrototypeFighter` adds only offline move snapshots, health, bounded attack hit sensing, events and reset. Native templates retain the existing procedural attacks. Once a pose/timing/interpolation changes, the shared evaluator retargets the authored joint angles to the prototype visual rig during that attack. The editor remains a fixed-length reference rig; its exact limb proportions differ from the prototype, so it is an angle-based retarget rather than pixel-identical silhouette playback. New kick templates use the prototype's 0.70-second duration; existing 0.80-second saved moves remain valid authored moves.

Edit `Content/PrototypeFighter.prefab` directly in Prefab Mode to author the fighter; the old scene-extraction command has been removed. Connecting gameplay requires this prefab and reports a clear error if it is missing. The copied no-friction material is owned under Content. The earlier articulated `PhysicalFighter` experiment remains in source/history but is not created by the offline game.

## Available flow

- Home → Create a Move → Punch/Kick → Simple editor. Select a coral handle; Rotate drags around its parent, IK drags wrists/ankles. Yellow indicates selection/root; the faint figure is the previous pose. Reach/angle limits keep lengths fixed. Root translation is locked.
- Select a timeline frame; edit its hold time in seconds, cycle interpolation, copy/paste, add a duplicate frame or delete a middle frame. Opening/final frames remain. Simple has up to 16 authored poses; undo/redo keeps up to 32 edits. Drag the time label to scrub; Play/Loop previews use the shared evaluator.
- Test starts Training with a cloned draft in A. It does not save or alter equipped data. Return with Edit Move. B remains the equipped second move.
- Save names the move and writes it locally. Keeping an existing name updates that move; changing its name saves a new copy. The library shows actual saved moves, punch/kick filters, four-card paging and A/B equip buttons. Fresh installations have no saved cards; built-in punch/kick still fill the initial loadout.
- Fight → Vs Computer → Start Fight. The opponent uses the same commands and trusted punch/kick profiles. Contact resolves health/KO/results/rematch. Training uses a passive physical dummy with reset.
- Touch: hold Left/Right, press/hold Jump for the prototype's variable-height jump; A/B trigger on button release. Keyboard: A/D or arrows, Space, J/K, Escape. Multiple pointers can move and attack independently. Pause/focus loss cancels held controls and pending jump anticipation; resuming is deliberate.
- Settings persist Master/Music/SFX, Mute, Shake and Reduced Motion. Shake starts off; Reduced Motion starts on. Original synthetic cues and two loops are candidates pending listening review. Effects and voices are capped.
- Advanced, local 1v1 and online are explicitly unavailable. Grid/zoom/pan authoring tools remain disabled in this bounded Simple editor.

## Data and safety

Moves live under `Application.persistentDataPath/moves-v1`. Schema validation bounds IDs, names, duration, joints, angles, keys and file size. Damage/timing/impulse limits come from trusted runtime profiles. During an active window, bounded samples along the actual striking hand/foot movement check against the target's capsule; range/dead-state filters and per-attack deduplication permit one hit per target.

Writes use flushed temporary files and atomic replacement with a previous-version backup. Unsupported atomic replacement fails safely. Invalid primary files are preserved; valid backups can load with warnings. Rename a recovered move to save a new copy. Invalid loadout bindings show a warning and use built-in fallbacks; they never execute corrupt move data.

Invalid/escaped physical motion resets the affected fighter without healing it, disables controls and pauses with a visible warning. **Reset Round** deliberately resets both fighters before continuing. Such a fault is a validation failure, not successful stability evidence.

The 1600×900 reference now expands to the actual safe-area aspect ratio rather than letterboxing a fixed frame. Full-width panels and the combat render texture resize with it; mobile orientation supports both landscape directions. This does not establish support for every Android device. Existing project settings currently require API 25 and ARM64; they were not changed. Older/32-bit devices and actual performance need a separate compatibility decision.

## Validation status

Compilation and Edit Mode scene authoring succeeded. Eleven pure C# contact-rule assertions passed outside Unity; source audio checks cover WAV format, bounds and endpoints. `Tools/check_prototype_reuse.py` checks nine original motion methods unchanged against the saved prototype baseline, permits only the approved turning-gate replacement within AnimatePose, and checks retained prefab tuning and UI-isolation wiring. `Tools/check_offline_bindings.py` checks 70 serialized UI paths. Executed NUnit tests cover template detection, the single-body/no-HUD/single-Canvas contracts, responsive geometry and Edit Mode preview restoration.

The user explicitly authorized Unity tests and offline gameplay checks on 2026-10-30. All 44 EditMode tests passed, including three pose-drag cancellation regressions. Scripted Play Mode checks passed movement/jump through touch handlers, pause/resume, joint dragging, undo/redo, snapshot testing, save/equip/reload, rematch and navigation cleanup using disposable saves. See [current evidence](../../Docs/Design-v2/OFFLINE_VALIDATION.md) for longer combat checks and remaining gates.

Second-finger input cancels an active editor drag; a fresh gesture can start afterwards. KO disables both fighters until reset/rematch. Device input/performance, subjective audio quality, usability and install/update acceptance remain separate requirements. Android packaging is deferred at the user's request; no APK release is claimed.

See [milestone ledger](../../Docs/Design-v2/OFFLINE_IMPLEMENTATION.md), [validation checklist](../../Docs/Design-v2/OFFLINE_VALIDATION.md), [audio provenance](Audio/README.md) and [asset manifest](../../Docs/Design-v2/ASSET_MANIFEST.md).

Responsive-layout evidence: [simulator captures and checks](../../output/responsive-ui/README.md). The current phone simulator fills its 2960×1440 safe area; all six Home buttons are inside it, and the arena render texture matches its viewport aspect ratio. Wide-phone cutout and tablet authoring captures are included.

The responsive UI also previews before Play. Preview graphics are temporary; saving/disable/Play transitions restore the authored layout. Feedback notifications use the footer instead of covering combat buttons. See the [M6–M10 review pack](../../output/m6-m10/README.md) for the actual gameplay/audio demonstration, listening sequence and remaining acceptance.
