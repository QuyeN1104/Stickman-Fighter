# Offline asset manifest

| Asset | Origin / usage | Rights / attribution | Evidence status |
| --- | --- | --- | --- |
| Aqua gym backdrop | Existing UIReview/Art/Gym.png; image generated for this project | Project-generated; source prompt recorded in UIReview art credits | Used by approved UI; device readability pending |
| Rounded/Circle shapes | Existing UI authoring helper; UI and arena surfaces. The reused prototype retains its original sprite references | Project-native procedural geometry | No third-party artwork copied |
| Offline fighter prefab/material | Extracted from the user's existing StickmanPrototype scene; original controller and installed Unity package shape sprites reused | Existing project source/art configuration; no external character implementation copied | Single-body prefab/tuning statically checked; gameplay not run |
| Joint handles and editor arrangement | User screenshot and StykAnimate interaction reference | No source/art copied; reference repository https://github.com/filippocalippo/StykAnimate-App | Approved adaptation; runtime interaction pending |
| Lilita One display type | Existing UIReview/Art/LilitaOne-Regular.ttf | SIL OFL 1.1; bundled OFL.txt; https://github.com/google/fonts/tree/main/ofl/lilitaone | License bundled; retain with distribution |
| Liberation Sans body type | Existing TextMesh Pro resources | Retain bundled font/license notices with distribution | Existing asset reused; no dependency upgrade |
| 16 short SFX/stingers | New deterministic oscillator/noise generator in Assets/StickFighter/Audio/generate_audio.py | Original synthesized project assets; no recordings or external pack | WAV format/peak/endpoints checked; listening/mix pending |
| Menu/editor and battle/Training music | Same generator; two distinct eight-second patterns | Original synthesized project assets; no sampled music | Loop endpoints checked; subjective quality/seams pending |
| Step/ready/kick/hurt variants | Explicit alias/pitch/gain reuse of existing cues | Same original audio source; reuse map in Audio/README.md | Event wiring implemented; playback pending |
| Impact stars, arcs, puffs and tint | Bounded native line geometry and sprite color changes | Project-native; no external VFX package | Code implemented; readability/device checks pending |

The synthetic audio is a review candidate, not an approved final mix. No asset search, paid purchase, external account or third-party audio dependency is required for this candidate. Final distribution still requires retaining all bundled font notices.
