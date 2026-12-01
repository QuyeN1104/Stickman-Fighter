# Stick Fighter — offline candidate guide

This is a development candidate. Installation, gameplay, audio quality and device performance still require review; it is not a validated release.

## Start and controls

Open the app to reach Home. Choose Training to practice, **Fight → Vs Computer** to face the AI, or **Fight → Local 1v1** to share a keyboard. Online and Advanced editing are planned for later.

Both fighters start each round with **500 HP**.

- Hold Left/Right to move. Press and hold Jump for a higher jump; release for a shorter one.
- Press **Left Ctrl** or click **Dash** for a short burst on the ground. Hold a movement key to choose the direction, or dash in the direction the fighter is facing. Dash has a five-second cooldown. Its button clears from top to bottom, as do the skill buttons during shared attack recovery.
- Press J, K, or L for Skill 1, 2, or 3. Hold Left Shift for Guard. Rebind these four controls in **Customize Fighter → Keyboard Controls**. Esc opens Pause during a regular match.
- Pause stops the round. Returning from the background keeps the pause screen until you resume.
- Reset restarts Training; after a match, choose Rematch, Edit Move or Home.

In Local 1v1, Player 1 uses WASD to browse and F to confirm. Player 2 uses the arrow keys and J. Both confirm a skin, then choose Skills 1, 2, and 3 from the shared move roster. The match begins as soon as both confirm the third skill.

| Local 1v1 | Move | Jump | Skills 1–3 | Guard | Dash |
| --- | --- | --- | --- | --- | --- |
| Player 1 | A / D | W | F / G / H | Q | Left Ctrl |
| Player 2 | Left / Right | Up | J / K / L | Right Shift | Right Ctrl |

## Create a move

1. Choose Create a Move and a punch/kick template.
2. Select a joint handle. Rotate changes its angle; IK lets you drag a wrist or ankle while preserving bone lengths. The root stays fixed.
3. Select a frame to edit its pose or hold time. A skill can last up to 0.50 seconds. Add Frame duplicates a pose, Copy/Paste transfers it, and Delete removes a middle frame. Undo/Redo reverses edits.
4. Play previews the timeline. Drag the time label to scrub. Test opens Training with a separate **Test Draft** button (**U**) alongside the equipped loadout. Use Back or **Esc** to return to the draft.
5. Save names the move in the library. In **Customize Fighter → Moves & Loadout**, select a saved move to edit or delete it. Use **+** to fill a skill slot or the trash icon to clear its assignment. **Appearance** lets you preview and equip owned cosmetics.

The existing prototype owns movement and native punch/kick animation. Edited moves retarget the reference skeleton's angles onto its visual rig, whose proportions differ slightly from the editor preview. Each attack can damage a target once in its active window.

## Audio and comfort

Settings stores Master/Music/SFX volume, Mute, Camera Shake and Reduced Motion locally. Shake starts off; Reduced Motion starts on. The synthetic music and sounds are candidates pending listening review.

## Data and recovery

Saved moves and loadouts stay on this device. Uninstalling the app or clearing its data can erase them; do not do either to troubleshoot without a backup. Each move update keeps a previous-version backup. Failed writes preserve existing data and show an error. A recovered move can be renamed to save a new copy if its primary file is damaged.

If a binding is unavailable, a warning appears and the affected slot uses a built-in fallback. If a physics fault pauses the game, use Reset Round; report that event as a bug.

## Review an APK candidate

Install only a candidate you recognize. The APK is a development/debug build for currently configured Android targets; it is not a store release. Keep its `.build.json` report when reporting a problem. Include the phone model, Android version, steps, expected/actual result and whether the problem repeats.

For update checks, use the same application ID/signing key and preserve app data. Do not uninstall between versions. Installation/update and data-preservation checks have not been run by the assistant.

Example move JSON files are included for developers and backup inspection; there is no in-app import button in this version. Keep the accompanying font licenses and asset credits with redistributed candidates.
