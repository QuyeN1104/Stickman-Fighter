# Offline Editor validation — 2026-10-30

Unity 6000.3.16f1, Linux Editor. The user explicitly authorized this test session. These records do not establish Android performance or install/update safety; SDK and APK work are deferred.

- [37 passing EditMode tests](editmode-results.json).
- [14 passing gameplay checks](gameplay-results.json): both movement directions/stopping, jump/release/pause, real joint raycast/drag, undo/redo, unreachable IK, timing, draft Test/return, save/equip/reload and match cleanup.
- [Standing and combat](match-results.jsonl): 60-second simulated standing, ten punches, ten kicks, ten resets and five real AI matches; three wins, two losses; post-KO attacks rejected.
- [Edited kick contact](authored-hit.json): a modified strike hip angle runs authored playback and reduces dummy health from 100 to 82.
- [Loaded feedback assets](feedback-assets.json) and [audio/VFX behavior](feedback-results.json): cue playback, volume storage/bounds, mute with visual feedback, paused-hit suppression, bounded voices/effects, shake-off and cleanup. User preferences restored.
- Actual rendered frames: [Home](Home-rendered.png), [editor](Editor-rendered.png), [Training](Training-rendered.png).

The camera-only `Home-runtime.png` capture was discarded because it omitted overlay UI; it is not visual evidence. Tests used unique temporary save directories, preserving existing player moves. See [remaining acceptance](../../Docs/Design-v2/OFFLINE_VALIDATION.md) and [manual/device checklist](../../Docs/Design-v2/ACCEPTANCE_CHECKLIST.md).

Opt-in tools under `Tools/verify_offline_*` require an owned Play session and explicit authorization. They are never invoked automatically on import, Play or build. Close other verification runs first; do not run multiple mutating checks concurrently against one Editor.
