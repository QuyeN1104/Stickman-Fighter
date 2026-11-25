# Prioritized Implementation Plan

Prepared: 2026-11-25. Baseline: inspected working tree, Unity 6000.3.16f1.

This is the execution plan for upcoming work. It supplements the historical [PLAN.md](PLAN.md); completion labels in older documents are not evidence that the current revision passes. All tasks below are pending unless explicitly described as existing implementation.

## Objective and scope

Deliver a reliable offline Android candidate: create a move, save and assign it, practice, fight the computer, receive correct progression, buy equipment, and resume with data intact. Complete this before expanding into multiplayer.

Existing systems should be reused: the UIReview entry scene, PrototypeFighter prefab, single-body StickmanController, shared move evaluator and validator, MoveStore, progression managers, and current screen controllers. Do not replace the fighter with the unused articulated PhysicalFighter experiment as part of this plan.

## Execution rules

- A plan task is not authorization to implement it. No gameplay or UI changes were made while preparing this document.
- For every new feature or UI change: build a concrete presentation with mock data, present it, wait for explicit UI approval, then connect its underlying logic. General implementation requests do not satisfy this approval gate.
- Verify whether a previous explicit approval covers the exact scope before asking again. Existing unrelated gameplay remains unchanged during UI review.
- Unity tests, Play Mode checks, Editor-driven verification, and CLI playtests require an explicit user request for that test session. Historical authorization is not assumed to cover new sessions.
- Write meaningful tests for changed nontrivial rules. Non-Unity static checks are allowed; a substitute JSON serializer does not validate Unity serialization.
- Preserve unrelated working-tree changes, player data, asset GUIDs, and prefab overrides. Use disposable directories for failure/recovery checks.
- Mark checks as Not run until evidence exists. Record source revision, relevant local changes, tool/runtime, result, and evidence path.
- Do not install packages, upgrade Unity, package Android, publish, or change the physics architecture merely to complete planning tasks. Android SDK/APK work was previously deferred and needs an explicit request to resume.

## Priority and dependency order

| Order | Task | Priority | Depends on | Completion gate |
| --- | --- | --- | --- | --- |
| 1 | T01 Establish current baseline and reconcile guidance | P0 | None | Current scene, controls, checks, and evidence documented |
| 2 | T02 Define persistence failure and recovery UI | P0 | T01 | Concrete UI approved |
| 3 | T03 Make progression writes and operations recoverable | P0 | T02 approval | Failure/restart checks preserve data and operation consistency |
| 4 | T04 Correct match statistics and achievement accounting | P0 | T01; T03 for durable rewards | Rule regressions pass |
| 5 | T05 Validate the current offline loop | P0 | T03–T04; explicit Unity test request | Current-revision regression evidence |
| 6 | T06 Review distinct shop move packs | P1 | T05 | Presentation and product behavior approved |
| 7 | T07 Implement and deliver move-pack presets | P1 | T06 approval; T03 | Three distinct valid presets; delivery failures recover |
| 8 | T08 Review achievement notifications and reward feedback | P1 | T04 | Presentation approved |
| 9 | T09 Connect achievement and purchase feedback | P1 | T08 approval; T03 | Correct, bounded feedback after confirmed success |
| 10 | T10 Close customization, layout, and input defects | P1 | T05; T07–T09 for final regression | Reproduced defects resolved and reviewed |
| 11 | T11 Prepare an Android candidate | P2 | T05, T07, T09, T10; explicit packaging request | Identified, reproducible development APK |
| 12 | T12 Complete physical-device acceptance | P2 | T11; named devices and test authorization | Device, persistence, and performance gates pass |
| 13 | T13 Complete usability review and handover | P2 | T12 | Three-user evidence and candidate-specific handover |
| 14 | T14 Scope later expansion | P3 | Offline acceptance | Separate approved briefs before implementation |

P0 protects correctness and player data. P1 completes the bounded offline experience. P2 establishes device readiness. P3 is deferred expansion. A newly reproduced crash, data loss, stuck input, or broken core route takes precedence over feature work.

## T01 — Establish the current baseline

**Work**

1. Record Git revision and existing local modifications. Keep the modified font, QualitySettings, TimeManager, validation output, and untracked local tooling separate from task changes.
2. Confirm `Assets/UIReview/Scenes/UIReview.unity` as the primary entry and `Assets/StickFighter/Content/PrototypeFighter.prefab` as the active fighter source.
3. Reconcile stale instructions: retired KeyboardCube references, missing old MVP documents, claimed absence of tests/build scripts, A/B-only assignment, rename-as-copy behavior, and old A–D attack mappings.
4. Document current behavior: 15 A–C gesture slots, five D Guard directions, edit retaining move ID, explicit copy creating a new ID, 50 saved moves, and 20 frames per move.
5. Inventory check scripts. Distinguish checks that execute production C# from scripts that simulate equivalent operations in Python.

**Files:** `AGENTS.md`, `Assets/StickFighter/README.md`, `Assets/UIReview/README.md`, `Docs/Design-v2/PLAN.md`, `ACCEPTANCE_CHECKLIST.md`, relevant `Tools/` scripts.

**Done when:** setup instructions match the actual project, stale acceptance steps are corrected, and each current claim is labeled implemented, verified, or pending. Preserve communication, UI approval, and explicit-test requirements when updating guidance.

## T02 — Review save-failure and recovery presentation

**Why:** wallet, inventory, achievements, and history currently catch storage errors without reporting failure to their callers. A purchase or claim can appear successful without durable data.

**Work**

1. Reuse existing notification and error surfaces for failed purchase, failed claim, failed match-result save, and recovered backup.
2. Present mock success, insufficient funds, unreadable data, failed write, pending recovery, and safe retry states.
3. Define what remains usable after each failure and prevent a retry from looking like a second charge or reward.
4. Explain recoverable outcomes in player language; keep paths, stack traces, and implementation details in logs.

**Files:** `ShopViewController.cs`, `AchievementsViewController.cs`, `OfflineGameController.cs`, existing error/notification presentation.

**Done when:** the user explicitly approves the concrete states and retry behavior. Underlying storage and economy changes wait for this approval.

## T03 — Make progression persistence and operations recoverable

**Confirmed source risks:** `CurrencyWallet` mutates its balance and reports success even if `Save()` fails; `ShopManager` spends coins before saving inventory; `AchievementManager` marks a claim and credits coins through separate writes. Move-pack delivery also happens after purchase and can fail without a useful error. Independent file writes do not make these operations atomic.

**Work**

1. Trace purchase, equip, claim, match reward/history, and move-pack delivery through every caller before editing shared code.
2. Return actionable save outcomes and stop publishing success when persistence fails. Reject invalid amounts and prevent balance overflow.
3. Use flushed temporary writes and safe replacement with a valid backup, following MoveStore's established approach where appropriate. Preserve corrupt originals and never replace a valid backup with unreadable data.
4. Validate schema, known item/achievement IDs, duplicates, progress bounds, and record shape at load boundaries. Recover valid backups with a visible warning.
5. Choose the smallest durable operation mechanism that coordinates affected files, including interrupted purchases, claims, and result rewards. Document the commit point and restart recovery before implementation; per-file atomic writes alone are insufficient.
6. Ensure operations can be retried without duplicate charges, items, rewards, or match records. Reject claims with no usable wallet.
7. Preserve existing saves with a bounded migration if the chosen design changes their format. Repair existing partial operations only when their intended outcome can be established; do not guess ownership or erase player data.
8. Surface failures through the approved T02 presentation.

**Files:** `Runtime/Economy/CurrencyWallet.cs`, `Runtime/Shop/ShopManager.cs`, `Runtime/Achievements/AchievementManager.cs`, `Runtime/History/MatchHistoryDatabase.cs`, `Runtime/Moves/MoveStore.cs` as a reference, and their presentation callers.

**Checks:** execute real production logic against disposable storage for successful operations, insufficient funds, repeated action, failed write, corrupt primary/valid backup, unsupported schema, interruption between writes, restart recovery, and overflow. Write Unity serialization coverage; run it only with explicit authorization.

**Done when:** each operation either completes durably once or reports a recoverable failure; restarting cannot silently lose a charge or duplicate a reward. Existing move/loadout saves remain readable.

## T04 — Correct statistics and achievement accounting

**Confirmed defect:** `FinishKnockout()` obtains the historical best streak from `GetStats()` and treats it as the current streak. A previous long streak can incorrectly advance the five-consecutive-wins achievement after a loss.

**Work**

1. Separate current streak from best streak while retaining existing summary callers. Preserve the current draw policy unless an explicit product decision changes it.
2. Verify combo increments, interruption, and timeout against actual hits. Current code uses 1.8 seconds; older guidance says 1.5. Document the chosen existing behavior before changing tuning.
3. Verify guard counts, damage, Training exclusion, and exactly one finalized result per match, including double KO and rematch.
4. Check health units before recording `playerHpPercent` and evaluating flawless victory; prove conversions against the actual health range.
5. Trace creation achievements through create, edit, copy, shop delivery, and deletion; count the event promised by each achievement description.
6. Verify Training progress excludes pause and is not counted twice on navigation.

**Files:** `OfflineGameController.cs`, `CombatExchange.cs`, `PrototypeFighter.cs`, `MatchHistoryDatabase.cs`, `AchievementManager.cs`, relevant tests.

**Checks:** five wins; four wins/loss/one win; historic best followed by loss; draw between wins; blocked contact; interrupted combo; timeout; duplicate result callback; Training exit; save/edit/copy distinctions.

**Done when:** saved records, visible summaries, and achievement progress agree with actual events. Update documentation to match verified behavior.

## T05 — Validate the current offline loop

**Work**

1. Run appropriate source/binding/scene checks after reviewing what each script executes. Repair stale assumptions rather than weakening assertions.
2. With explicit authorization, compile in Unity and run relevant EditMode tests. Record test counts for this revision; do not reuse the historical 44-test result as a current pass.
3. With explicit authorization, exercise Home → create → edit → save → assign → Training → CPU fight → result → claim → buy → equip → restart.
4. Cover cancel/release outside controls, simultaneous pointers, pause/focus loss, KO rejection, reset/rematch, and returning from unsaved draft testing.
5. Recheck recent move-management behavior: stable edit ID, copy independence, delete confirmation, binding fallback, tombstones, and both data limits.

**Files:** existing `Tests/Editor/`, `Tools/`, `OFFLINE_VALIDATION.md`, `ACCEPTANCE_CHECKLIST.md`, candidate-specific `output/` evidence.

**Done when:** no reproduced crash, data loss, stuck input, broken core navigation, post-KO damage, or duplicate reward remains. Any unexecuted Unity check stays explicitly pending.

## T06 — Review three distinct shop move packs

**Why:** `OnShopMovePackPurchased()` currently creates default Punch/Kick/Guard data and changes only the name.

**Work**

1. Present Dragon Uppercut, Tornado Kick, and Iron Wall Guard as distinct mock motion previews in the existing editor/shop style.
2. Show intended timing, limb path, Guard cost/recovery, delivery confirmation, and a full-library failure state.
3. Agree whether the packs are authored templates only or change trusted combat profiles. Do not promise launch force, 360-degree movement, or extra damage that the existing rig/profile cannot provide.
4. Define treatment of already-owned packs and previously generated moves. Never overwrite user-edited moves.

**Done when:** motion presentation, descriptions, delivery/recovery, and existing-owner behavior are approved. No new preset gameplay is connected before approval.

## T07 — Implement move-pack presets and safe delivery

**Work**

1. Add the three approved presets to `MoveFactory` using the existing joint tracks, interpolation, proportions, and validator.
2. Map catalog IDs to the correct factory; keep damage and impulse in trusted profiles.
3. Check capacity and validity before purchase completion; coordinate durable delivery through T03.
4. Handle existing ownership using the approved policy. Preserve IDs and authored content; retries must not add duplicate moves.
5. Match shop descriptions to implemented behavior. Assign punches/kicks to A–C and Guard to D.

**Files:** `MoveFactory.cs`, `MoveValidator.cs`, `ShopManager.cs`, `OfflineGameController.cs`, shop/library presentation, move tests.

**Checks:** distinct track data, valid limits, interpolation endpoints, contact behavior, Guard costs, full library, failed delivery, restart/retry, existing owner, and unchanged edited moves.

**Done when:** all three purchased templates are visibly distinct and usable through save/assign/Training; delivery is durable and recoverable. Unity motion/contact checks require explicit authorization.

## T08 — Review achievement and reward feedback

**Work**

1. Reuse the current top-center notification for unlock, claim, purchase, and error examples.
2. Demonstrate multiple unlocks without covering controls, replacing critical failures, or flashing excessive notifications.
3. Present reward sound and mute/reduced-motion states; reuse existing cues unless a distinct sound materially improves clarity.

**Done when:** the presentation and sound behavior are approved. Approval is required before wiring new progression event behavior.

## T09 — Connect notifications to confirmed outcomes

**Work**

1. Subscribe to achievement events once and clean up subscriptions with their owner.
2. Emit unlock/claim/purchase feedback at the approved durable completion point from T03. Recovered or failed operations must not falsely announce success.
3. Bound notification duration and pending messages. Preserve critical storage warnings.
4. Honor existing volume, mute, pause/focus, and comfort settings; update provenance if a sound asset is added.

**Files:** `OfflineGameController.cs`, `GameFeedback.cs`, achievement/shop views, audio assets and provenance only if needed.

**Done when:** each completed action produces the approved feedback once, failed actions remain actionable, and scene reentry does not duplicate event subscriptions.

## T10 — Close customization, layout, and input defects

**Work**

1. Verify existing Moves/Skins/Accessories tabs before rebuilding anything. Test ownership, equipment, empty states, navigation, and restart.
2. Inspect accessories while facing both directions and during stand, run, jump, punch, kick, Guard, and recoil. Correct only reproduced placement problems.
3. Check narrow/wide landscape, cutouts, and tablet layout: text readability, touch reach, editor handles, dialogs, bindings, and notifications.
4. Verify movement + jump/attack/Guard using simultaneous pointers, cancellation, outside release, and focus loss. Check keyboard and gamepad separately where supported.
5. Present mock revisions and obtain approval before changing layout or introducing new visual states. Keep existing unrelated combat unchanged during review.

**Files:** relevant UIReview screen assets/builders, `UiReviewSafeArea.cs`, combat controls, gear view, fighter prefab and accessory presentation as needed.

**Done when:** approved repairs have evidence at the affected sizes/input routes; no incidental hierarchy rebuild, tuning changes, or lost prefab overrides occur.

## T11 — Prepare an identified Android candidate

**Entry gate:** explicitly resume previously deferred SDK/APK work. Confirm a representative phone, supported minimum hardware, and access to the required Editor Android module. Do not silently change API/architecture support.

**Work**

1. Reuse `AndroidCandidateBuilder`; verify active Android target, saved scene, compile state, identifier, version, signing approach, and output location.
2. Build a development APK and retain its `.build.json`, source identity, local-diff identity, SHA-256, build log, credits, and guides.
3. Record actual minimum SDK and architecture from current settings/report rather than copying historical claims.
4. Preserve signing identity for update testing. Keep signing secrets out of committed files and review artifacts.

**Done when:** the candidate can be identified and installed for acceptance. A successful build alone does not establish device readiness or authorize store publication.

## T12 — Complete physical-device acceptance

Use [ACCEPTANCE_CHECKLIST.md](ACCEPTANCE_CHECKLIST.md), corrected by T01. Record phone/OS, resolution, refresh rate, build hash, tester, and date.

**Work**

1. Verify clean offline install, launch, full player loop, physical multitouch, safe areas, both landscape orientations, Back, background, and deliberate resume.
2. Verify saved moves/loadouts, equipment, coins, achievements, history, and audio settings across restart and same-signature update without uninstalling.
3. Exercise storage interruption/recovery only with backed-up disposable data. Never corrupt real player files for a test.
4. Measure ten minutes of mixed editing/Training/combat. Existing provisional targets: 60 fps, p95 frame interval ≤20 ms, p99 ≤33.3 ms, and no active-play stalls >100 ms after warm-up. Record method and actual results.
5. If targets fail, measure CPU/GPU, allocation, rendering, or physics cost and fix the largest demonstrated cause. Do not introduce broad pooling/refactors without evidence.
6. Review audio on the device for clipping, loop seams, repeated cues, mute, and pause cleanup; review effects for readability and comfort.

**Done when:** the agreed device matrix passes required gates, or a supported-device limitation is explicitly accepted. Simulator captures and Editor timings cannot close this task.

## T13 — Usability review and handover

**Work**

1. Observe three unfamiliar testers using [USER_PLAYTEST.md](USER_PLAYTEST.md). Record help, errors, and completion of create/save/assign/fight.
2. Prioritize observed blockers; follow UI review before implementing revised presentation. Recheck the affected flow after each repair.
3. Produce a candidate-specific video with audible feedback: edit → save → assign → Training contact → CPU result → reward → rematch.
4. Deliver build identity, operating guide, credits, known limitations, test evidence, and unresolved issues. Update the plan with actual completion evidence.

**Done when:** the bounded offline version has current device and usability evidence. Publication remains a separate requested action.

## T14 — Deferred expansion

These are future planning tracks, not work to implement during offline stabilization:

| Order | Track | Required next deliverable |
| --- | --- | --- |
| 1 | English/Vietnamese localization | Inventory strings/fonts, review Settings and longest-text mock states, approve UI, then select the smallest fitting implementation |
| 2 | Local 1v1 | Approve one initial input/device arrangement, player ownership, HUD/results, and reward policy before connecting a second player |
| 3 | Online multiplayer | Separate feasibility brief covering authority, nondeterministic physics, move validation, disconnects, latency, and hosting; review lobby/error UI before implementation |
| 4 | Advanced move editor | Define one concrete capability beyond Simple; approve its UI and data compatibility before extending the editor |
| 5 | Articulated fighter | Separate prototype and acceptance criteria if requested; preserve the accepted offline controller |

No networking dependency or architecture is selected by this document. Multiplayer scope, localization priority, and online service choices need a later product decision.

## Execution ledger

For each task, append: status, UI approval reference if required, changed files/commit, tests written, checks actually run, evidence links, limitations, and next dependency. Use Pending, Awaiting UI approval, In progress, Awaiting explicit test request, Awaiting device evidence, or Complete.

Start with T01, then prepare the T02 mock failure states. T03 must wait for approval of those states. T04 rule investigation may proceed independently after T01, but durable reward integration depends on T03. No calendar estimate is committed until the P0 baseline and required user/device availability are established.

## Evidence used to prepare this plan

- Source: `OfflineGameController`, `CurrencyWallet`, `ShopManager`, `AchievementManager`, `MatchHistoryDatabase`, `SkillLoadout`, `MoveStore`, and `AndroidCandidateBuilder`.
- [Existing roadmap](PLAN.md), [Round 11 implementation](ROUND11_UI_AUDIT.md), [historical validation ledger](OFFLINE_VALIDATION.md), and [acceptance checklist](ACCEPTANCE_CHECKLIST.md).
- Planning used static source inspection only. No Unity tests, Play Mode sessions, builds, device checks, or gameplay implementation were performed.
