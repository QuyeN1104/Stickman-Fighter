# Offline feedback candidate pack

All 18 WAVs were generated specifically for this project with the checked-in
[Python source](generate_audio.py), using oscillators and deterministic synthetic noise.
No sampled recordings, external music, or third-party audio assets are included.
There are no third-party attribution requirements for these generated files.

Regenerate with `python3 Assets/StickFighter/Audio/generate_audio.py`. This overwrites
only the 18 named files under `Resources/StickFighterAudio`. The generator checks
the mono/16-bit/22050 Hz format, sample count, endpoint silence and source peak cap.
These checks do not establish that playback, mixing or mobile performance is correct.

| Files | Use |
| --- | --- |
| menu_loop, battle_loop | Distinct eight-second, loopable original patterns |
| select, back, confirm, error | Button and navigation feedback |
| frame, play, save, equip | Editor/library actions |
| jump, land, swing | Executed movement/attack events, including misses |
| hit, dummy, ko | Resolved contact and KO events only |
| victory, defeat | Actual match outcomes |

The runtime also accepts these explicit reuse aliases; they do not allocate extra clips:

| Semantic event | Clip and variation |
| --- | --- |
| step | land at reduced gain; alternating 0.96/1.04 pitch; 220 ms minimum interval |
| ready | confirm, once at the start transition |
| kickswing | swing at 0.85 pitch; ordinary swing is the punch cue |
| stronghit | hit at 0.85 pitch; dummy remains the lighter alternate impact |
| hurt | error at 1.3 pitch, a short nonverbal cue; 180 ms minimum interval |

`GameFeedback` owns one music source, eight non-spatial SFX sources and eight reused
line-renderer effects. Repeated cues are rate limited; full voice capacity drops a
new cue instead of allocating more sources. Master/Music/SFX/mute preferences and
optional shake and Reduced Motion are saved through PlayerPrefs. Shake defaults off;
Reduced Motion defaults on and suppresses shake/swing arcs and effect expansion.
Hit stars remain readable with fixed geometry and a brief fade. `Flash(victim)` tints
up to two cached fighters briefly and restores each original sprite color on expiry
or cleanup. Gameplay effects
freeze while paused; navigation/reset clears effects and active SFX. One active
AudioListener must be supplied by the production scene.

The synthetic sounds and short musical phrases are implementation candidates.
Device playback, loudness, loop seams, clipping/masking and subjective quality still
need user-authorized listening/playtest review. They are not an approved final mix
or a replacement for the milestone's required audio evidence.
