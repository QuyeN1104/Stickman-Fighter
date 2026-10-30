# M6–M10 offline candidate review

Unity 6000.3.16f1, Linux Editor. The user authorized Unity tests and offline gameplay checks, and explicitly kept Android SDK/APK work deferred. This is an Editor candidate, not an accepted Android release.

## Delivered implementation

- **M6:** responsive UI also fits before Play. Temporary preview graphics are not saved; disable/save/Play transitions restore authored state. The original scene file stayed byte-for-byte unchanged during the save-copy check and remained clean. Original controller movement/animation methods are unchanged.
- **M7:** all 16 cues and two music loops are connected. Settings, mute, pause and actual event playback are checked. Source WAV analysis covers format, endpoints, RMS and peaks; the conservative all-slider source peak bound is 0.848. Subjective listening approval remains open.
- **M8:** actual misses/hits produce distinct events; pause/reset/focus cleanup passes. Notifications use the footer clear of combat buttons, and the existing effect/voice pools remain bounded. Physical-display comfort/readability review remains open.
- **M9:** automated Editor evidence is below. The ten-minute mixed Editor session completed: 600.24 seconds, 594 sampled frames and 593 ownership/pool audits, with the saved loadout reloaded successfully. Editor frame timings did not meet the provisional gameplay targets and are not Android performance evidence. Real Android input/storage/performance and three unfamiliar-user playtests remain open.
- **M10:** guide, examples, credits, demonstration video, listening sequence, scoped source patch and integrity-checked review archive are prepared. SDK/APK/clean-install/update remain deferred by user instruction.

## Review media

- [Actual gameplay demonstration](offline-demonstration.mp4): edit a kick, save/equip it, deal actual Training contact damage, win a real AI match and rematch. Unity AudioRenderer captures only game output. It is an automated five-fps Editor recording, **not a game-performance measurement**. [Media verification](demo-review.json) includes the video hash, non-silent opening audio and all flow checks.
- [Labeled listening sequence](audio/listening-sequence.wav), [cue timestamps](audio/README.md), [source audio report](audio/source-audio-review.json). This audition sequence is separate from actual gameplay audio.
- [Download review pack](StickFighter-offline-review.zip) and [SHA-256](StickFighter-offline-review.zip.sha256). The pack is not an APK or standalone Unity project. Use it with the existing repository; its source patch targets baseline 5e4ee2c and does not include unrelated user changes.

## Validation evidence

| Check | Evidence |
| --- | --- |
| 44 EditMode tests passed | [Complete results](editmode-results.json) |
| Edit Mode restore/temporary graphics | [Two focused tests](preview-tests.json), [save-copy preservation](preview-save-copy.json) |
| 15 gameplay smoke checks passed | [Results](gameplay-results.json), including notice/button clearance |
| 20 alternating touch-release cycles passed | [Records](control-release.jsonl) |
| Actual whiff/hit/pause/reset/focus lifecycle passed | [Five checks](feedback-lifecycle.jsonl) |
| Ten-minute mixed Editor session | [Summary](soak-summary.json), [raw frame samples](soak-frames.csv), [state](soak-status.txt) |

The previous intermittent movement-stop failure was a fixture timing issue under a throttled Editor: physics was still processing the previous command when the test checked speed. The repeated-release fixture now waits for zero native input and completed physics deceleration. All twenty cycles stopped at zero velocity; native movement code was not changed. This does not establish physical-device input behavior.

Two recorder attempts were discarded, not counted as successful: focus-loss policy silenced the first; the second queued kicks out of range, preventing approach because the original prototype intentionally locks grounded movement during kicks. The successful recorder explicitly simulates focus only during its owned capture, approaches before attacking, and restores audio preferences. It does not assign damage or force a match result.

Use [USER_PLAYTEST.md](../../Docs/Design-v2/USER_PLAYTEST.md) for listening and three-user usability review. Use [ACCEPTANCE_CHECKLIST.md](../../Docs/Design-v2/ACCEPTANCE_CHECKLIST.md) for physical devices. Device-specific FPS, storage/restart/update, keyboard/gamepad/multipointer routing and subjective comfort are not established by these Editor records.
