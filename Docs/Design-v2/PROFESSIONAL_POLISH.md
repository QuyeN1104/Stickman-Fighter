# Professional polish upgrade

Status: UI proposal awaiting explicit approval. Baseline: `9aed4ac`. The existing working controller, save format, audio preferences and navigation remain the production implementation. This proposal does not claim a completed or mobile-validated release.

## Visual direction

Keep the established aqua/teal/navy/yellow/coral design system, readable white editor surfaces and friendly stick characters. The new arena uses believable gym materials, a warm sunset key and cool structural shadows. Realism comes from architecture, perspective and grounding, rather than replacing the stick fighters with realistic people. This direction extends the environment treatment in the existing DESIGN.md and requires review before becoming canonical.

The three new prefabs under `Assets/UIReview/Polish` are separate proposals. They do not replace the main scene's prefabs, appear in Build Settings, or invoke combat/save logic. Inspector selection is mock presentation behavior. Timeline keys, mirror, pan/zoom, test and save shown here are proposed controls, not newly implemented gameplay features. Authoring captures are in `output/polish-review`.

## Repository research

Pinned revisions, licenses reported by GitHub and inspected file paths are saved in `output/polish-review/reference-revisions.json`. Source and assets were not imported from these repositories.

| Reference | Inspected source | Finding and intended adaptation |
| --- | --- | --- |
| [StykAnimate](https://github.com/filippocalippo/StykAnimate-App/tree/def97214c2b491fbce82647f625a73f78416c6d8) | `src/canvas-interactions.mjs`, `docs/TIMELINE-DIRECT-EDIT.md`, architecture docs | Nearest-handle selection, segment hit targets, clear stage/tool/inspector separation and larger key targets. Adapt the interaction principles to the existing fixed-length rig and touch input; keep a single cancelable gesture and one undo operation per drag. |
| [hitstop](https://github.com/wrwcmaster/hitstop/tree/a0eff0a19a714b32c386d7b0e13ff3bdb82880d1) | `src/engine/combat/combat.ts`, README | Resolve a strike once, then emit the feedback bundle. Our damage/contact authority stays in the existing fighter adapter; visual intensity follows confirmed events rather than creating extra hits. |
| [Unity Alien Fighting Game](https://github.com/maclo4/Unity-Alien-Fighting-Game/tree/d0c16aaa7152c51aeb5f4bf59a4aab30e4e9c738) | `Assets/scripts/Hitbox.cs`, `Assets/scripts/Hurtbox.cs`, README | Separate hit detection from hurt/reaction state. Keep debug hit geometry out of the player HUD. Preserve the existing bounded contact and per-attack deduplication instead of adopting another controller. |
| [Simple2DParallax](https://github.com/m039/Simple2DParallax/tree/43d7e9f9a24ebb5e85ad1bb9245e4ca2ab0209de) | `Runtime/Scripts/Parallax/ParallaxManager.cs`, `BaseParallaxLayer.cs` | Camera-relative layer offsets create depth. For this fixed arena, use restrained far/mid/near movement only after camera framing is approved; a static background plate by itself is not parallax. |

## Current gaps and target behavior

| Area | Current implementation | Target after approval |
| --- | --- | --- |
| Simple editor | Fixed-length pose dragging, bounded frames/history, copy/paste, timing, playback, save/test work | Consistent larger selection affordances, complete tool states, clearer timing/phase feedback and view controls |
| Advanced editor | Visual prototype; production route is unavailable | Joint-track editing over the same validated move document, selection, keys, scrub, grouped history and return to Simple without losing data |
| View tools | Grid/zoom/pan are disabled in the bounded editor | View-only zoom/pan/fit with pointer-safe gestures; viewport state does not enter saved move data |
| Authored combat | Joint-angle retargeting onto the original procedural fighter | Compare authored vs played pose, fix visible discrepancies within existing constraints, preserve native movement |
| Hit feedback | Eight bounded line effects, tint/shake controls, existing synthetic cues | Directional strike arcs, short impact bursts, foot dust, grounded shadows, readable health echo and restrained confirmed-hit emphasis |
| Arena | UI art plus a physical render texture | Purpose-built environment plate, aligned world floor, character shadows and distinct quiet fighting/HUD regions |
| Audio | Sixteen cues and two loops, mute/preferences/pause/focus handling | Better transients and layering after audition; distinguish swing, body contact, strong contact and KO; no extra cue per duplicate contact |

## Implementation sequence after UI approval

Each row is a separate reviewable commit. Estimates are engineering time, not a new two-week delivery promise; the total depends on pose retargeting findings and device access.

| Step | Inputs / dependencies | Output | Acceptance | Estimate |
| --- | --- | --- | --- | --- |
| P1: visual review | Current UI and approved palette; repository findings | Simple/Advanced/Battle proposal prefabs, full-screen captures, arena source/prompt | Explicit approval of the new editor controls, environment and impact treatment | Prepared; approval pending |
| P2: editor view controls | P1 approval; existing pointer/drag ownership | Select/rotate/IK states; fit, pan and bounded zoom; mirror draft operation | Zoom/pan do not change saved angles; active drag cancels on second pointer, pause, navigation or disable; one history entry per gesture | 1–2 days |
| P3: advanced tracks | P2; shared move model and evaluator | Grouped joint rows, scroll, key selection, insertion/delete/copy/paste, interpolation and scrub | Simple/Advanced round-trip preserves a document; protected endpoints remain; bounds/history caps enforced; undo restores multi-key edits atomically | 2–3 days |
| P4: pose playback fidelity | P3; original fighter prefab | Reviewed mapping and strike timing fixes | Reference angles match mapped runtime joints within documented tolerance; original movement methods unchanged; authored contact still occurs once per target | 1–2 days |
| P5: grounded arena | Approved battle composition; generated plate | World-aligned background, soft character shadows, optional restrained depth layers | Floor art matches collider height; art fills wide/tablet safe areas; no new Canvas or camera overlay; fighters remain readable | 1–2 days |
| P6: impact presentation | P4/P5; existing feedback events and eight effect slots | Swing arc, directional impact, landing dust, health echo and KO emphasis | Whiff never produces contact flash; pooled count stays bounded; pause/reset/focus clear effects; reduced motion suppresses shake/ghost motion | 1–2 days |
| P7: sound pass | P6 event list; current mixer/preferences | Auditioned punch/kick/contact/KO mix, loop balance | One cue per event, no clipping at maximum supported mix; pause/focus/mute work; user listening approval | 0.5–1 day |
| P8: acceptance | All approved changes; named devices and unfamiliar users | Automated regression evidence, device performance report and updated handover | Complete create → edit → save → equip → fight flow; three-user review; measured input/layout/storage/performance on named phones | 1–2 days plus external review |

Advanced editing should use the existing `JointTrack` / `PoseKey` document format and shared evaluator. Define how Simple's pose cards project those joint-channel keys before implementing independent key dragging; do not introduce a second incompatible document format. Preserve the current Simple limit of 16 poses and history limit of 32 operations unless a reviewed requirement changes them. Root translation stays locked; all angle/length validation remains authoritative. The short landscape dock shows three leg/body channels with 48-unit key targets; the complete channel list needs the reviewed scrolling/grouping behavior in P3.

Hit-stop is a later behavior change, not present in the stills. Before adding it, centralize ownership with the existing pause/focus state so it cannot overwrite a pause or leave global time frozen. Start with a short confirmed-hit emphasis; evaluate comfort and actual physics timing before retaining any global time-scale change. Never copy the general-purpose level-up/full-screen-flash recipe into every punch.

Before expanding behavior, address the observed Editor hot-reload limitation: a live recompilation can preserve attack/initialized flags while dropping transient profile, voice-array and event state. Recover the current session only with restart permission; then define explicit reinitialization/cancellation at reload boundaries and verify it without duplicating actors, subscriptions or audio pools. The visual proposal does not change these gameplay lifecycles.

## Review and verification boundaries

The project uses the Built-in render pipeline. No URP conversion, package installation, controller replacement, online multiplayer or SDK/APK work is included. The Unity craft skill's 3D lighting/toon recipes do not apply to this 2D game; the existing art bible remains the source for UI colors. References consulted: `art-direction.md`, `game-feel.md`, `vfx.md`, `visual-scorecard.md`; Unity 6000.3 [ObjectPool](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Pool.ObjectPool_1.html) and [Time.timeScale](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Time-timeScale.html).

Captures are UI authoring stills rendered in an isolated preview scene, not combat recordings or proof of working proposed features. No runtime game flow, persistence, AI or damage logic is added before approval. Existing earlier approval covers the old offline UI; it does not approve this enlarged Advanced editor scope. Device timing, subjective audio quality, dynamic VFX and full-game professionalism cannot be established by screenshots.
