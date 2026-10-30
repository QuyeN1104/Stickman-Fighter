# Responsive UI fix — 2026-10-30

The old safe-area component preserved a fixed 1600×900 frame, leaving Aqua side/top margins. The shared layout now expands its virtual bounds to the safe-area aspect ratio. Screen roots and full-width panels expand; related Home elements stay grouped; edge/center anchors move controls while text, nested cards and stick-figure geometry keep their proportions. The screen background and tint fill the whole viewport behind insets. The combat render texture follows its viewport aspect ratio to avoid stretching fighters.

No screen prefab was regenerated and existing scene overrides were preserved. No Android SDK/build work was performed.

## Actual phone simulator

- [Home](simulator-home.png): captured at 2960×1440. Content bounds exactly match the simulator safe area; all six Home buttons are inside it; one active Canvas. [Measurement](simulator-home.json). The Pipeline script separately reported its Editor panel size as 1103×748; this is not the simulated device framebuffer size.
- [Move editor](simulator-editor.png): real handles, selection and timeline after runtime initialization.
- [Training](simulator-training.png): the arena viewport is 1850×432 reference units and the render texture is 1850×432; their aspect ratios match. [Measurement](simulator-arena.json).
- [42 passing EditMode tests](editmode-results.json), including five new layout regressions. [14 passing runtime checks](gameplay-results.json) include actual handle raycasting/dragging, IK, timeline validation, movement and save/equip/navigation in the simulator.

An initial simulator smoke run reported that movement had not stopped after release. The diagnostic rerun passed all 14 checks; native movement code was not changed. This transient is recorded rather than treated as a proven gameplay fix. Physical-device input/performance still needs review.

## Additional layout authoring captures

These use isolated scene copies and the same layout component; gameplay is not run for these stills, so some labels/figures are preview data.

| Case | Home | Editor | Training | Battle |
| --- | --- | --- | --- | --- |
| 1600×900, full safe area | [View](16x9/Home.png) | [View](16x9/SimpleEditor.png) | [View](16x9/Training.png) | [View](16x9/Battle.png) |
| 2340×1080, asymmetric insets: left 96, right 24, bottom 30 | [View](wide-phone/Home.png) | [View](wide-phone/SimpleEditor.png) | [View](wide-phone/Training.png) | [View](wide-phone/Battle.png) |
| 1600×1200 tablet, bottom inset 24 | [View](tablet/Home.png) | [View](tablet/SimpleEditor.png) | [View](tablet/Training.png) | [View](tablet/Battle.png) |

Static checks also cover fifteen aspect/safe-area combinations, seventy UI bindings and preservation of ten original controller methods. Device simulation does not establish universal Android compatibility or performance.
