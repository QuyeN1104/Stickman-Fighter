# Offline game candidate

Press Unity's **Play** button to start the offline game. The Editor defaults its Play entry to `Scenes/OfflineGame.unity` when no other entry is configured, so the prototype and presentation-only UIReview scene do not run alongside it. This does not replace or save the scenes you are editing. **Tools > Stick Fighter > Offline > Use offline game for Play** restores this entry explicitly; **Use active scene for Play** opts into reviewing the active scene instead.

The old `Assets/UIReview/Scenes/UIReview.unity` is a static presentation reference: its Training fighters and pose controls intentionally have no gameplay/posing logic. Do not use that scene as the game entry. You can also open `Scenes/OfflineGame.unity` by itself to inspect the actual game hierarchy.

The scene is not added to the user's build profiles. Re-author it in Edit Mode through **Tools > Stick Fighter > Offline > Build game scene**. Save/discard any changes to OfflineGame first; regeneration replaces that generated scene. The builder uses the approved native prefabs without rebuilding or saving UIReview.

## Available flow

- Home → Create a Move → Punch/Kick → Simple editor. Select a coral handle; Rotate drags around its parent, IK drags wrists/ankles. Yellow indicates selection/root; the faint figure is the previous pose. Reach/angle limits keep lengths fixed. Root translation is locked.
- Select a timeline frame; edit its hold time in seconds, cycle interpolation, copy/paste, add a duplicate frame or delete a middle frame. Opening/final frames remain. Simple has up to 16 authored poses; undo/redo keeps up to 32 edits. Drag the time label to scrub; Play/Loop previews use the shared evaluator.
- Test starts Training with a cloned draft in A. It does not save or alter equipped data. Return with Edit Move. B remains the equipped second move.
- Save names the move and writes it locally. Keeping an existing name updates that move; changing its name saves a new copy. The library shows actual saved moves, punch/kick filters, four-card paging and A/B equip buttons. Fresh installations have no saved cards; built-in punch/kick still fill the initial loadout.
- Fight → Vs Computer → Start Fight. The opponent uses the same commands and trusted punch/kick profiles. Contact resolves health/KO/results/rematch. Training uses a passive physical dummy with reset.
- Touch: hold Left/Right; Jump and A/B trigger on button release. Keyboard: A/D or arrows, Space, J/K, Escape. Multiple pointers can move and attack independently. Pause/focus loss cancels held controls; resuming is deliberate.
- Settings persist Master/Music/SFX, Mute, Shake and Reduced Motion. Shake starts off; Reduced Motion starts on. Original synthetic cues and two loops are candidates pending listening review. Effects and voices are capped.
- Advanced, local 1v1 and online are explicitly unavailable. Grid/zoom/pan authoring tools remain disabled in this bounded Simple editor.

## Data and safety

Moves live under `Application.persistentDataPath/moves-v1`. Schema validation bounds IDs, names, duration, joints, angles, keys and file size. Damage/timing/impulse limits come from trusted runtime profiles. Each attack can hit a target once during its active window with its designated limb.

Writes use flushed temporary files and atomic replacement with a previous-version backup. Unsupported atomic replacement fails safely. Invalid primary files are preserved; valid backups can load with warnings. Rename a recovered move to save a new copy. Invalid loadout bindings show a warning and use built-in fallbacks; they never execute corrupt move data.

Invalid/escaped physical motion resets the affected fighter without healing it, disables controls and pauses with a visible warning. **Reset Round** deliberately resets both fighters before continuing. Such a fault is a validation failure, not successful stability evidence.

Android layouts fit the 1600×900 design inside safe areas, letterboxing other aspect ratios; mobile orientation supports both landscape directions. This does not establish support for every Android device. Existing project settings currently require API 25 and ARM64; they were not changed. Older/32-bit devices and actual performance need a separate compatibility decision.

## Validation status

Compilation and Edit Mode scene authoring succeeded. Eleven pure C# contact-rule assertions passed outside Unity; source audio checks cover WAV format, bounds and endpoints. NUnit regression definitions cover move evaluation/validation, persistence failure/recovery, IK and rig lifecycle.

**No Unity tests, scripted playtests or new Play Mode session were run.** Physical tuning, contact integration, touch interactions, five AI matches, listening quality, device performance and install/update behavior remain unverified. Android Build Support is absent from this Editor installation, so no APK was built. This is an unvalidated development candidate, not a completed release.

See [milestone ledger](../../Docs/Design-v2/OFFLINE_IMPLEMENTATION.md), [validation checklist](../../Docs/Design-v2/OFFLINE_VALIDATION.md), [audio provenance](Audio/README.md) and [asset manifest](../../Docs/Design-v2/ASSET_MANIFEST.md).
