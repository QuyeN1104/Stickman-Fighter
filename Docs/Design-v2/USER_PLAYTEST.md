# Offline candidate usability and feedback review

Use the exact candidate/source identity in the handover. This is a human review protocol, not evidence that three people have completed it. Record three unfamiliar testers as A, B and C; no personal names are needed. Adult proxies may be used. Android SDK/APK work remains deferred, so Editor sessions must be labeled as Editor sessions.

## Unassisted tasks

Give each tester the goal without explaining button locations. Record time, wrong turns, help and failures.

1. Create a kick or punch with a visibly different pose. Preview it, undo and redo a change.
2. Save it with a chosen name, find it in My Moves and equip it to slot A.
3. Try it in Training, reset and return to editing without losing the move.
4. Enter Vs Computer, finish a match and rematch. Explain which fighter won.
5. Change music/SFX volume, mute, pause, leave the app/window and return. Resume deliberately.

Afterward ask which control was confusing, whether misses and hits were distinguishable, whether joint handles were easy to select, and whether any sound or visual feedback was uncomfortable. Do not infer success from a tester saying they liked the art.

| Tester | Candidate / environment | Create/save/equip/fight completed? | Time / help | Failures / observations |
| --- | --- | --- | --- | --- |
| A | Pending | Not run | Pending | Pending |
| B | Pending | Not run | Pending | Pending |
| C | Pending | Not run | Pending | Pending |

## Listening and visual review

Use the labeled listening sequence and the actual gameplay demonstration in the handover. Check device speakers and headphones when Android packaging resumes.

- Confirm music does not mask impacts, UI cues remain clear, loops are comfortable, and there is no obvious clipping or abrupt burst.
- Compare misses, valid hits, damage, KO and result feedback; a miss must not look like a hit.
- Verify mute still leaves readable visual feedback, Shake Off is still, and Reduced Motion is comfortable.
- Review Home, editor, Training and match screens at the selected display size. Notifications must not cover action controls.

Record a specific timestamp/screen, expected/actual behavior and severity for each issue. Fix blockers, then recheck the failed tasks. Keep subjective approval separate from source-WAV checks and automated runtime assertions.

## Acceptance still requiring devices

Use [ACCEPTANCE_CHECKLIST.md](ACCEPTANCE_CHECKLIST.md) for physical touch/multipointer, keyboard/gamepad routing, Android Back/background/resume, storage/restart/update and performance. Simulator or Linux Editor results cannot close those device gates. Do not mark M9 or an Android release accepted until the required evidence exists.
