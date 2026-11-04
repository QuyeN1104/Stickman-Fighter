# Round 5 UI review

Open [index.html](index.html) locally. It uses the existing Gym image from the repository; no network access is needed.

This is an interactive **presentation prototype**, not an installed Unity gameplay update.

- Guard activates while held; drag between center/up/right/down/left without releasing.
- Both fighters have red HP and yellow stamina bars. Proposed fixed recovery: held 4 ST/s, released 12 ST/s.
- Save UI offers all 20 A–D combinations and 5 Guard combinations, including multiple selection.
- Demo controls show short impact slow motion, knockback before KO, and DOUBLE KO.
- Audio is opt-in; Reduced Motion removes camera shake.
- Saves are in memory only; reload resets sample data.

[Full Vietnamese review notes](../../Docs/Design-v2/ROUND5_UI_REVIEW.md).

44 local Chrome UI checks passed; see [verification.json](verification.json). No Unity tests, physics simulation, actual storage or combat changes were run. Source comparison found 143 Unity project files unchanged.

The files named preview-*.png are reviewed screenshots. draft-battle.png is an intermediate capture.
