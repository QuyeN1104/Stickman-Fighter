# Stick Fighter — two-week checkpoint and complete playable schedule

Status: revised planning estimate, not a delivery guarantee or completed-work report.
Implementation update (2026-10-30): offline UI approved; M1–M8 candidates run on the existing UI scene. The user explicitly authorized Unity tests and offline gameplay checks; executed results are tracked in [validation evidence](OFFLINE_VALIDATION.md). Android SDK work and APK packaging are deferred at the user's request. See [implementation ledger](OFFLINE_IMPLEMENTATION.md); current statuses supersede the original source-inspection baseline below.
Controller decision update: the user requested retaining StickmanPrototype's existing control system. Offline M1 now reuses that single-body controller instead of the articulated replacement proposed below. Editor angles are retargeted to its visual rig; the saved move format remains compatible. Physical/input/feedback acceptance still requires execution evidence.
Scene setup update: gameplay now uses the existing UIReview scene and its original Canvas. The separate OfflineGame candidate is archived, the forced Play redirect is removed, and the UI scene is the build entry. Current setup and checks are documented in the implementation/validation ledgers.
M6–M10 update: Edit Mode preview, notification clearance and Editor validation are implemented. Actual gameplay/audio video, listening material and a review handover are available in [the review index](../../output/m6-m10/README.md). Device/human acceptance remains open; SDK/APK work stays explicitly deferred.
Requested target: a complete playable version with polished audio and visual feedback.
Recommended target: four calendar weeks for a bounded offline version; two weeks is an interim checkpoint.
Start: Week 1 begins with the next agreed five-day work block. No calendar dates are assumed.
This revision supersedes the earlier 48-hour create-and-test demo estimate.

## 1. What “complete playable” means

Deliver one coherent Android offline game loop:

Home → create or edit a custom move → save → equip → Training or Fight → Vs Computer → win/lose → rematch or revise the move.

Mandatory scope:

- One arena, one assisted physical fighter body preset, punch and kick templates.
- Simple editor: selection, direct rotation, hand/foot IK, pose timing, preview, undo/redo and safe local save/load.
- Two equipped move slots, persistent loadout and usable touch movement/jump/attack controls.
- Training dummy with contact damage, reset and return to editing.
- A basic computer opponent, player/opponent health, KO, win/lose, rematch and return navigation.
- Vibrant UI consistent with DESIGN.md, including functional Home/Fight navigation and essential settings.
- The complete bounded audio/VFX package in sections 5–6, integrated with actual game events.
- Installable APK, operation guide, asset attribution, known limitations and validation evidence.

“Complete” applies to this bounded offline version. It does not mean the complete long-term product pictured in every concept. Advanced editing, local 1v1, online multiplayer, content sharing, progression and store release remain deferred.

Vs Computer must work. Training must work. Local 1v1 and Online remain visibly labeled unavailable/coming later; their buttons cannot launch empty scenes. Do not represent unavailable features as finished.

## 2. Feasibility and capacity

Assume one developer comfortable with Unity/C#, six focused hours per working day, five working days per week, an available Android phone and working build tools.

| Delivery | Capacity | Assessment |
| --- | ---: | --- |
| Two weeks | 60 h total | Not credible for the complete scope above from the inspected prototype |
| Four weeks | 120 h total: 96 planned + 24 reserve | Working estimate for the bounded offline version, conditional on the physics gate and reuse of suitable assets |
| Full product including Advanced/local/online | Not estimated here | Requires separate design and implementation time |

The four-week estimate includes finding/adapting a small reusable audio pack and simple sprite/particle effects. It does not include original soundtrack composition, voice production, bespoke character animation or a large environment-art commission. Asset availability and usage rights must be checked during M0.

Do not count weekends, AI tooling, unverified historical code or unspent reserve as guaranteed free capacity. At two hours per working day, the same 120-hour budget is approximately 60 working days.

The largest uncertainty remains reproducing the current stickman's feel with articulated physics. Four weeks is an estimate, not a promise. If the early gate fails, re-estimate before committing the remaining editor and polish work.

### Existing baseline

Source inspection for the earlier schedule found:

- Assets/Scripts/StickmanController.cs has movement, jump handling, hard-coded Punch/Kick selection and transform-based visual posing.
- Tools/ contains prototype/verification helpers; their presence does not prove that checks pass.
- No active custom move editor, general move-data execution, contact-damage system or custom save/load was found in the inspected gameplay source.
- Older Docs and Assets/_Project implementations/reports are deleted locally. Do not restore or count them as completed work without a separate instruction.
- No completed general v2 technical specification is present; M0 produces a bounded implementation contract.
- Image concepts and design documents are references, not working screens.

Preserve unrelated local changes. Use new isolated gameplay assets/scenes where necessary; do not overwrite the current prototype.

### Project rules and validation ownership

[AGENTS.md](../../AGENTS.md) prohibits running Unity tests unless the user explicitly requests them. This schedule lists future acceptance requirements; it does not authorize the assistant to run EditMode/PlayMode tests, batch-mode tests or scripted Unity verification/playtests.

Write relevant tests and perform non-Unity static checks as appropriate. The user can execute the acceptance checks or explicitly request an execution session. Record unexecuted checks as “not run”; do not mark them passed or silently remove them to meet the deadline. Required checks still need evidence before claiming a validated complete version.

## 3. Milestone schedule and budget

“W2D1” means the first working day of Week 2, not calendar Day 1. Each workweek has five six-hour days. Unallocated capacity is defect/integration reserve and carries forward. Planned hours sum to 96; total reserve is 24.

| ID | Window | Hours | Dependencies | Output |
| --- | --- | ---: | --- | --- |
| M0 | W1D1 | 6 | None | Baseline, bounded contract, device record and asset manifest |
| M1 | W1D2–D4 | 14 | M0 | Physical fighter feasibility and stable baseline |
| M2 | W1D5–W2D1 | 10 | M1 | Shared move runtime, contact rules and feedback-event contract |
| M3 | W2D2–D4 | 14 | M2 | Simple pose editor, timeline and physics-preview round trip |
| M4 | W2D5–W3D1 | 8 | M3 | Safe persistence, undo/redo and equipped move library |
| M5 | W3D2–D3 | 8 | M2, M4 | Playable Vs Computer match, KO/results and rematch |
| M6 | W3D4 | 6 | M4, M5 | Vibrant navigation, complete touch flow and settings shell |
| M7 | W3D5–W4D1 | 8 | M0, M2, M6 | Integrated music, SFX and persistent audio controls |
| M8 | W4D2 | 6 | M2, M5, M7 | Integrated combat/UI VFX and optional shake controls |
| M9 | W4D3–D4 | 10 | M1–M8 | Validation evidence, playtest findings and blocker fixes |
| M10 | W4D5 | 6 | M9 | APK, final evidence, guide and attributed assets |

### Honest two-week checkpoint

By the end of Week 2, aim to show physical movement, data-authored attacks, the Simple editor and a successful edit → preview → physical test loop. Persistence begins at the end of Week 2 and finishes in Week 3.

This checkpoint is incomplete: the AI match, full saved loadout, integrated audio/VFX package and final validation are still scheduled afterwards. Do not call it the complete playable version.

If the two-week deadline is immovable, agree on a smaller product first: either a polished battle demo with preset moves or an authoring/training prototype. Neither silently replaces the complete offline version above.

## 4. Detailed milestone contracts

### M0 — Baseline, scope and asset preparation
**Window:** W1D1. **Budget:** 6 h. **Dependency:** none.

**Inputs:** current project, target Android phone/toolchain, current visual references and proposed audio/VFX inventory.

**Work:** record current behavior and source/build identity; prepare the first installable baseline; name the target device/OS/refresh rate. Freeze joint/angle/time conventions, commands, match states, save ownership and feedback events. Select candidate music/SFX and verify their usage terms. Record file origin, attribution requirements, allowed use and any editing performed. Choose one gym-art direction and simple reusable impact artwork.

**Outputs:** baseline build/blocker report, minimum implementation contract, device record, asset manifest and prioritized task list.

**Acceptance:** the baseline installation and known failures are recorded; every required cue/effect has either an approved candidate or a clearly identified asset task. Missing rights or unavailable assets are blockers, not presumed resolved. No original composition or elaborate effects are accidentally budgeted as free work.

### M1 — Assisted physical fighter
**Window:** W1D2–D4. **Budget:** 14 h. **Dependency:** M0.

**Inputs:** prototype proportions/motion, bounded rig contract, arena and baseline.

**Work:** reuse the user-selected StickmanPrototype controller and its existing single Rigidbody2D/capsule, movement/jump tuning, foot placement and procedural punch/kick visuals. Keep offline hit sensing, authored-angle retargeting and feedback in the adapter. The earlier articulated replacement is superseded by the user's explicit controller decision; do not rebuild locomotion.

**Outputs:** physical fighter, passive contact target, tuning values and feasibility scene/video when executed.

**Acceptance:** stands for 60 seconds, moves/stops in both directions, jumps/lands, performs ten punches and ten kicks, receives ten moderate contacts and resets ten times without NaNs, stuck controls, invalid motion or fault recovery. The editor reference skeleton retains fixed bone lengths; runtime visuals retain the original controller's proportions.

**Gate G1:** if unsuccessful at W1D4, allow one focused correction of at most four reserve hours. If still unsuccessful, document the cause and revise the deadline/scope. Preserve the explicitly selected prototype controller; do not silently replace it to pass a check.

### M2 — Shared move/combat runtime
**Window:** W1D5–W2D1. **Budget:** 10 h. **Dependency:** M1.

**Inputs:** stable rig mapping/limits, physical contacts and minimum contract.

**Work:** define move keys/duration/interpolation and trusted attack profiles. Implement validator, evaluator and start/stop lifecycle shared by built-in/custom moves. Add attack windows, contact filtering, per-attack hit deduplication, bounded damage/health and reset cleanup. Define semantic feedback events carrying move instance, event kind, position and intensity, so audio/VFX do not infer impacts from animation frames.

**Outputs:** Punch/Kick data plus a data-only variant, damage-ready target, feedback hooks and focused rule tests.

**Acceptance:** key/boundary evaluation and invalid-data cases have meaningful tests; a variant needs no new move-name branch. Self/floor/inactive contacts do not damage; one eligible strike cannot damage every tick while overlapping. Stop/reset clears active windows and owned state. Attack-start, valid-hit, damage-received, landing and KO hooks have clear single-owner triggering rules.

### M3 — Simple editor and preview
**Window:** W2D2–D4. **Budget:** 14 h. **Dependency:** M2.

**Inputs:** move document, evaluator, rig mapping and DESIGN.md.

**Work:** build a nonphysical posing rig; select/rotate fixed-length segments and pose hands/feet with two-segment IK. Add five template poses, timeline thumbnails, Add/Duplicate/Delete pose, editable timing, playback and scrub. Implement provisional edit transactions. Test snapshots the draft, resets the physical sandbox and returns to editing afterwards. Default interpolation in the Simple UI is Smooth; broader runtime interpolation support does not require Advanced UI.

**Outputs:** editable Punch/Kick templates and an edit → intended preview → physical test → edit flow.

**Acceptance:** taps do not nudge poses; unreachable targets clamp without flipping; edits respect joint limits. A second finger cancels the current drag before pan/zoom. Timing validation preserves a usable opening pose. Scrubbing does not simulate reverse physics. Physical testing uses an immutable snapshot and preserves the draft on return.

**Gate G2:** demonstrate changed punch/kick movement at the two-week checkpoint. If more than one working day late, revise the remaining estimate; do not consume all QA time.

### M4 — Persistence, history and loadout
**Window:** W2D5–W3D1. **Budget:** 8 h. **Dependency:** M3.

**Inputs:** working editor and validated versioned move format.

**Work:** add bounded undo/redo snapshots, Save As, loading, dirty-state prompts, compatible rig/schema identifiers and safe temporary write/replace with a recoverable valid previous save. Build a small local library and persistent A/B bindings.

**Outputs:** reusable saved moves, loadout and reliable history.

**Acceptance:** two custom moves and bindings survive restart with unchanged keys. One drag is one undo action; undo/redo restores dirty state correctly. Corrupt/failed writes do not destroy a previous valid file. Missing/incompatible moves disable only the affected binding with an explanation.

### M5 — Required Vs Computer match loop
**Window:** W3D2–D3. **Budget:** 8 h. **Dependencies:** M2, M4.

**Inputs:** common movement/attack commands, damage/health, equipped custom moves and physical fighter.

**Work:** add one basic opponent: approach, stop at useful range, attack on a cooldown and recover using the same commands/state rules as the player. Use one fixed difficulty and arena. Add short ready/start state, health display, KO, win/lose, rematch and return. Player custom moves must work in actual fights, not only on a dummy.

**Outputs:** a complete bounded offline battle loop; AI is mandatory, not reserve-funded stretch work.

**Acceptance:** five full short matches cover player victory and loss. KO stops further attacks/damage; results are unambiguous; rematch resets both fighters, effects and health; leaving the match cleans up runtime objects. No complex tactics, learning, campaign or difficulty menu is required.

### M6 — Navigation, touch and settings shell
**Window:** W3D4. **Budget:** 6 h. **Dependencies:** M4, M5.

**Inputs:** working editor/library/Training/AI match, DESIGN.md and vibrant Home/Fight concepts.

**Work:** connect Home, Create, My Moves, Training and Fight; enable Vs Computer and label other modes unavailable. Complete movement/jump/A/B multipointer input, Back behavior, safe areas and pause/resume. Add settings surfaces that M7/M8 will wire to real audio/shake preferences. Reuse UI components and one arena background.

**Outputs:** a coherent navigable offline game with no broken core routes.

**Acceptance:** all core routes are usable; unsaved navigation asks before discarding edits; pointer cancellation cannot leave controls held. Application focus loss pauses/resumes predictably without an attack burst or double input. No core label/control is clipped by the target device's safe area.

### M7 — Music, SFX and audio preferences
**Window:** W3D5–W4D1. **Budget:** 8 h. **Dependencies:** M0, M2, M6.

**Inputs:** rights-cleared audio candidates, event hooks, match lifecycle and settings shell.

**Work:** integrate the exact bounded cue inventory in section 5. Separate Music and SFX mix controls; add a Master control, mute and persistence. Tune headroom and per-event playback limits. Route audio from actual runtime/UI events. Add short transitions for changing music states and explicit handling of pause/background/resume/reset.

**Outputs:** a mixed offline audio package, persistent settings and completed attribution list.

**Acceptance:** every required cue is audible in its intended context; UI actions make one cue, scrub/drag does not spam sound, and ghost previews cannot produce real impact/KO sounds. Music does not stack across navigation/rematch; pause/background/resume follows section 5. Mute is respected immediately and survives restart. Repeated contacts cannot create an uncontrolled audio burst. Record representative device playback checks when authorized/executed.

### M8 — Visual feedback and presentation polish
**Window:** W4D2. **Budget:** 6 h. **Dependencies:** M2, M5, M7.

**Inputs:** contact positions/intensity, UI states, result states, approved palette and simple effect assets.

**Work:** implement section 6's bounded effects, using the same resolved events as SFX. Tune impact placement, short motion trails, small jump/landing accents, damage/KO presentation and menu/editor feedback. Pool or reuse short-lived effects where needed; bound simultaneous effects. Add optional camera-shake control, default off.

**Outputs:** consistent child-friendly feedback that makes attacks, misses, impacts, selection and outcomes readable.

**Acceptance:** a whiff has a swing cue but no false hit burst; one valid hit has one coordinated sound/impact accent. Effects never cover editing handles or essential controls. Pause freezes gameplay effects; rematch/navigation clears them. Shake-off is actually still; no flashing/strobing or violent injury imagery.

**Gate G3 — feature freeze:** required audio/VFX are present before final QA. Extra effect variants cannot replace completion of missing core cues or gameplay behavior.

### M9 — Validation, audio/VFX review and playtest
**Window:** W4D3–D4. **Budget:** 10 h. **Dependencies:** M1–M8.

**Inputs:** integrated release candidate, test definitions, target device and available testers.

**Work:** prepare/run acceptance checks under the project execution rule: Unity test/playtest execution requires an explicit user request. Gather user-run evidence where applicable. Cover rule/lifecycle/contact cases, a ten-minute mixed session, five AI matches, saving/reloading, mute/settings persistence and pause/background/resume. Observe three unfamiliar testers creating a move and completing a match; identify adult proxies if child testers are unavailable. Address release blockers.

**Outputs:** build/device-specific report, executed/not-run checklist, playtest findings, audio/VFX checklist and fixes.

**Acceptance:** evidence covers no crashes/data loss/stuck controls/invalid normal-operation physics, complete create/save/equip/fight flow and all required cues/effects. Provisional target: 60 fps, p95 frame interval ≤20 ms, p99 ≤33.3 ms, no >100 ms active-play stalls after warm-up; record measurements rather than presume a pass. Report audible clipping/masking, spammed cues and visible effect overlap. All testers complete the core flow with assistance recorded; recheck failed portions after corrections.

A 30 fps fallback is a changed target requiring explicit acceptance. Unrequested/unexecuted Unity checks remain not run, so validated completion stays pending until evidence exists.

### M10 — Build and handover
**Window:** W4D5. **Budget:** 6 h. **Dependency:** M9.

**Inputs:** candidate with required evidence, asset manifest and known limitations.

**Work:** package the APK, example moves, operating guide, final source/build identity, demonstration video and attribution. Prepare clean-install/update scenarios; execute Unity-driven checks only when explicitly requested. Review changed files and run git diff --check without staging unrelated changes.

**Outputs:** installable offline game, source changes, guide, example saves, asset credits and honest QA summary.

**Acceptance:** clean install and update evidence preserve valid moves/audio settings; video demonstrates editing, saving, a real AI match, result/rematch and audible feedback. No unresolved blocker involves crashes, data loss, broken navigation or unstable normal-operation physics. If required evidence has not been executed, deliver a candidate labeled unvalidated rather than a completed validated release.

## 5. Required audio package

Budget uses reusable short clips and two loopable tracks, not a bespoke production library.

| Category | Required inventory | Trigger/behavior | Acceptance evidence |
| --- | --- | --- | --- |
| Music | One menu/editor loop; one Training/battle loop | One active music owner; short transition when context changes | No layering or duplicated loop after ten transitions/rematches |
| UI | Confirm/select, back/cancel, invalid-action cue | One sound on committed action, not each pointer sample | No click spam during drag/scrub; invalid save has clear feedback |
| Editor | Pose/key commit, save/equip success | May reuse UI clips; fire once after commit/success | Failed save never plays the success cue |
| Movement | One footstep clip with small safe variation, jump, landing | Grounded step and actual launch/landing events | No airborne footsteps; landing sound once per landing |
| Attacks | Punch swing, kick swing | Trusted move cue/time crossing; play once per attack cue | Whiffs sound different from valid contact |
| Contact | Light impact and stronger impact, short hurt cue | Resolved contact; deduplicate by attack/contact policy; rate-limit hurt voice/nonverbal cue | Sustained overlap cannot fire a sound every physics tick |
| Match | Ready/start, KO, win and lose stingers | Once per state transition | No duplicate KO/result sounds or stinger pileup on rematch |

Approximately 16–18 unique short SFX/stinger files plus two music loops; some UI/editor/match cues may reuse clips. Keep reuse explicit in the manifest. Use playful nonverbal hurt/KO cues, not frightening screams; no recorded dialogue or localization-dependent voice acting.

Audio settings: Master, Music and SFX sliders plus Mute. Store locally and apply at startup before playback. Maintain intentional default volume/headroom; feedback must still work visually with sound off.

Pause/background policy: fade/suspend music and pause gameplay cues; permit deliberate pause-menu UI clicks while focused. On resume, restore one current track at the chosen settings without replaying old hits or result events. On focus loss, stop UI playback too. Resume requires the normal pause flow. Reset/scene exit removes obsolete one-shots and owned sources.

Mixing acceptance is a practical target-device listening check: impacts remain clear above music, there is no obvious distortion or abrupt full-volume burst, and repeated legitimate sounds have bounded polyphony. Exact final gains follow actual assets; do not assign arbitrary universal loudness values before listening.

## 6. Required visual-effects package

| Context | Required feedback | Boundaries / acceptance |
| --- | --- | --- |
| UI | Press feedback, selected state, short transitions, success/error indicator | Selection also uses shape/text; no constant bouncing or unreadable moving labels |
| Pose editor | Selected joint/limb, endpoint target, reach/limit indicator and faint prior pose | Quiet mist canvas; do not obscure handles; bone length remains fixed |
| Attack | Short punch/kick motion accent | One reusable arc/trail family; custom moves use trusted cue timing, not name-specific code |
| Valid hit | Small contact star/flash, bounded directional spark and brief victim tint | Actual contact position; limited size/lifetime; no full-screen flash |
| Movement | Small takeoff/landing puff | One simple shared effect; no dust emission while airborne |
| Health/KO | Readable health change, clear KO/result entrance | No gore, frightening death scene or repeated KO effects |
| Camera | Optional short, low-amplitude impact shake | Default off; saved preference; does not move controls or editing canvas |

Audio and visual effects listen to the same semantic events but do not decide damage, physics or resource costs. They can be disabled or finish playing without changing combat results. Ghost posing and scrub previews cannot generate combat impacts.

Explicitly excluded from this version: real hit-stop/time-freeze, cinematic finishing moves, screen-filling particles, elaborate shaders, dynamic lighting overhaul, haptics and many character-specific effect sets. These are not prerequisites for coherent feedback.

## 7. Acceptance summary and completion definition

A complete playable offline version must have evidence for all of these:

1. A new player edits a template, saves it, equips it and uses it against the dummy and computer opponent.
2. Save/load and settings survive restart/update; failed writes preserve valid data.
3. A complete win/loss/rematch loop works; exiting cleans up combat/audio/effects.
4. Punch/kick, whiff/hit, jump/landing and KO/results have readable synchronized audio/visual feedback.
5. Music, Master/Music/SFX, Mute and optional Shake settings work and persist.
6. Pause/background/resume never duplicates music, replays stale cues or leaves input held.
7. Actual Android performance, touch behavior and uninterrupted mixed play are recorded on the named device.
8. Rights/attribution for every shipped audio/effect asset are recorded.
9. No known release blocker remains; deferred modes are honestly labeled.

A visual concept, compiled project or written test is not execution evidence. This planning update runs no Unity checks.

## 8. Deferred scope and cut policy

| Deferred | Why / revisit after |
| --- | --- |
| Full Advanced editor and lossless mode switching | Needs separate track/history usability work after Simple editing is reliable |
| Local 1v1 | Needs two-player input/readability validation |
| Online multiplayer/accounts/sharing | Requires a separate networking/service design after offline combat is stable |
| Campaign, progression, ranks and monetization | Additional game/product systems beyond the bounded offline loop |
| Complex AI, difficulty tiers, guard/stamina/cancel depth | Requires more combat rules and balance work |
| Original soundtrack/voice acting, large SFX libraries | Separate production budget; reusable assets satisfy this version |
| Store release | Separate distribution/release work after device acceptance |

Cut decorative variations, extra background art and effect complexity first. Required audio categories, VFX readability, safe persistence, physics bounds, input cleanup and final validation are not optional polish to remove while retaining the “complete” claim.

Record actual effort and remaining reserve daily. If half of the reserve is spent before G2, re-estimate the remaining milestones. If a major gate fails, change the deadline or explicitly renegotiate scope. Do not promise to recover by skipping QA or silently dropping the AI battle.

Not checked during this revision: live Unity behavior, asset availability/usage rights, APK toolchain, playback mix or device performance. The schedule assumes suitable reusable assets and a viable early physics prototype; these remain the main delivery risks.
