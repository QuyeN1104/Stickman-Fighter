# Skill editor control cleanup

The Simple editor is the usable move authoring screen. This cleanup removes the controls classified as inactive, placeholders, or redundant in the control audit.

| Removed from the Simple editor | Reason |
| --- | --- |
| Grid, 100%, Pan | No runtime behavior |
| Fit | Resets scale to 1 without fitting the pose. Zoom is unavailable. |
| Simple and Advanced | Simple has no alternate usable mode. Advanced only shows an availability hint. |
| Joint and Move tabs | The existing inspector already shows joint properties. Neither tab changes it. |
| Pose Studio, Pose preview, Fixed bone lengths, and Pose Preview near Loop | Supplementary labels that take space from the editor |
| Guard entry and recovery estimate | Its two lines overlap the timeline controls. Guard calculations and the move library's estimate remain available. |

Preserve joint handles, pose tools, move types, Undo and Redo, Test and Save, and the working timeline controls. Keep the editor layout, existing routes, and Advanced editor assets. This pass does not address the separately identified Root reset behavior.

The on-disk scene and Simple editor prefab, including their metadata, were backed up before the cleanup. The backup preserves the original prefab IDs and activation states. See [backup and restoration instructions](../../output/skill-editor-before-cleanup/README.md).
