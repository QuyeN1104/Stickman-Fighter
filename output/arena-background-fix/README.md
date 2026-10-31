# Arena background compositing fix

The arena camera cleared its render texture to opaque cyan. The UI displayed that texture over the gym artwork, hiding the arena behind the fighters.

The live camera now clears to transparent black. The saved runtime setup does the same for both Training and Battle and explicitly requests an ARGB32 render texture. The scene builder also sets transparent clearing for new and existing arena cameras. Collision geometry, fighters and controls are unchanged. This reveals the existing gym; it does not integrate the unapproved sunset-arena proposal.

Inspected the current rendered fighter layer: the background pixel at `(8, height - 8)` has alpha **0** and the texture format is `R8G8B8A8_SRGB`. [Arena layer with transparency](arena-layer.png). Static scene ownership and all 70 UI bindings passed; scoped whitespace checks passed.

The current user-owned Play session was not restarted. Asset auto-refresh is temporarily deferred until it exits Play, with a one-shot callback that reenables refresh on entering Edit Mode. This avoids the known hot-reload loss of transient combat/feedback references. Source changes will import/compile after Play ends; the current session already has the camera fix applied. No gameplay regression suite or physical-device tests were run for this presentation-only change.
