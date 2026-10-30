# Existing UI scene consolidation

The existing `Assets/UIReview/Scenes/UIReview.unity` is now the game scene. Its original Canvas and all 18 screen instances are reused. Play uses the open scene setup; the separate OfflineGame candidate is archived and excluded from the build list.

- [1600×900 layout](16-9/Home.png)
- [2340×1080 wide layout](wide/Home.png)

These are isolated Edit Mode authoring renders. They show complete, unduplicated layout geometry and an opaque full-viewport background on a wider screen. The review badges/text are the authored labels before runtime relabeling. No game controller Start/Update, physics simulation, Unity tests or assistant-driven Play Mode checks were executed to create them.

The UI retains its aspect ratio and fits safe areas; unused margins use the same Canvas background rather than showing another UI below. Existing Home overrides are preserved. Runtime interaction and real-device layout remain unverified.
