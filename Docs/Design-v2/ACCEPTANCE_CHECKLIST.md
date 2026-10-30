# Offline candidate acceptance record

Status: manual/device procedures prepared, not executed against an APK. Automated Editor results are recorded separately in [the validation ledger](OFFLINE_VALIDATION.md). Complete this against a specific APK; leave missing evidence as **Not run**. Unity tests and assistant-driven playtests require a separate explicit user request under AGENTS.md; the user authorized the current offline check session.

## Build and device identity

Record APK filename/SHA-256, `.build.json`, source commit, tester/date, phone model, Android version, display resolution/refresh rate and installation method. Use a phone plus tablet or foldable for layout coverage; responsive layout is not proof of support for every Android device. Current minimum API/architectures are recorded in the build report.

| Gate | Procedure | Required result | Status / evidence |
| --- | --- | --- | --- |
| G1: prototype movement | Stand 60 seconds; move/stop both ways; jump/land; perform 10 punches, 10 kicks, receive 10 contacts and reset 10 times | Original controller feel; no stuck input, invalid physics, spontaneous faults or duplicate HUD | Not run |
| G2: pose editing | Open both templates; tap a joint without moving; rotate; drag wrist/ankle beyond reach; cancel with a second finger; add/duplicate/delete poses; change timing; scrub/play | Fixed lengths, bounded reach, stable selection, valid timeline; a canceled drag leaves usable controls | Not run |
| G2: history and Test | Change one pose in a drag, undo/redo; Test the unsaved move in Training; return; navigate away with unsaved edits | One drag is one undo action; snapshot executes; draft survives Test; discard prompt works | Not run |
| M4: persistence | Save two custom moves; equip A/B; restart app; inspect names, keys and bindings | Both moves/bindings survive; renamed saves create copies | Not run |
| M4: recovery | On a disposable development save directory, retain copies first; exercise corrupt-primary/valid-backup, missing move and failed-write scenarios | Clear warning; valid original/backup preserved; only affected binding falls back | Not run |
| M5: matches | Finish five Vs Computer matches including win and loss; try attacking after KO; rematch; leave during match | No post-KO damage; clear result; health/input/effects reset; no abandoned actors or sound | Not run |
| M6: navigation/touch | Follow Home → Create → Save → My Moves → Equip → Training → Fight → Result → Home; hold movement while jumping/attacking; release outside button; press Back | Routes work; canceled pointers release; one input owner and one correctly scaled UI | Not run |
| M6: layouts | Check narrow/wide landscape, tablet and notched/cutout safe areas; rotate or resize where supported | No clipped controls, exposed underlying scene, blocked joint handles or inaccessible navigation | Not run |
| M6: lifecycle | Pause during movement/attack; background app; return and resume deliberately | No held controls, queued attack burst or duplicate track; gameplay remains paused until Resume | Not run |
| M7: audio | Trigger select/back/error, pose/save/equip, step/jump/land, punch/kick miss, light/strong hit/hurt, ready/KO/win/loss | Appropriate cue once per event; no airborne steps, ghost hits, contact spam or clipping | Not run |
| M7: mix/settings | Change Master/Music/SFX and Mute; restart; transition/rematch ten times; pause/background/resume | Preferences survive; mute immediate; music never stacks; no stale sounds replay | Not run |
| M8: effects | Compare misses/hits; inspect trails/puffs/tint and editor selection/reach/previous pose; disable shake; pause/reset/exit | Hits distinct; essential UI readable; shake-off still; effects freeze/clear correctly | Not run |
| M9: performance | Record ten minutes of mixed editing, Training and AI combat on a named device/build | Provisional 60 fps; p95 frame interval ≤20 ms, p99 ≤33.3 ms; no active-play stalls >100 ms after warm-up; record actual measurements | Not run |
| M9: usability | Observe three unfamiliar testers create/save/equip a move and finish a fight; record help and errors | All finish core flow; confusing steps and blockers recorded and corrected | Not run |
| M10: clean installation | Install on a clean disposable device/profile and launch | Home opens; all offline assets available; no required network | Not run |
| M10: update | Back up data; install a newer version with identical app ID/signing key without uninstalling | Saved moves/loadout/audio settings survive; no incompatible signature/version error | Not run |
| M10: demonstration | Record editing → save → equip → real AI fight → result → rematch with audible feedback | Video identifies candidate/device and shows the complete flow | Not run |

## Defect record

For each failure record gate, APK hash, device, reproducible steps, expected/actual behavior, screenshot/log/video, severity, fix commit and recheck result. Crashes, data loss, stuck controls, broken core navigation and unstable normal-operation physics block acceptance. An unexecuted check is not a pass.

Do not uninstall or clear real player data to investigate recovery. Use backed-up disposable data. Do not weaken performance targets or remove required audio/VFX silently to close a milestone.
