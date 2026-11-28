# Offline feedback candidate pack

Unity loads clips by basename from `Resources/StickFighterAudio`.

| Supplied file | Installed clip |
| --- | --- |
| IA_01_punch-light_core_48k24.wav | hit.wav |
| IA_02_punch-heavy_core_48k24.wav | strongpunch.wav |
| punch.mp3 | stronghit.wav, the kick impact |
| ko.mp3 | ko.wav |
| block.wav | block.wav |
| itemequip.mp3 | equip.wav |

The [original audio generator](generate_audio.py) writes candidate WAVs to
`output/generated-stickfighter-audio`.

| Files | Use |
| --- | --- |
| menu_loop, battle_loop | Distinct eight-second, loopable original patterns |
| select, back, confirm, error | Button and navigation feedback |
| frame, play, save, equip | Editor and library actions, with Equip also played after a successful shop purchase |
| jump, land, swing | Executed movement/attack events, including misses |
| hit, strongpunch, stronghit | Normal punch, punch dealing at least 15 HP of damage, and kick impact |
| dummy, block, ko | Light punch on the dummy, protected hit, and knockout |
| victory, defeat | Actual match outcomes |

The runtime also accepts these explicit reuse aliases; they do not allocate extra clips:

| Semantic event | Clip and variation |
| --- | --- |
| step | land at reduced gain; alternating 0.96/1.04 pitch; 220 ms minimum interval |
| ready | confirm, once at the start transition |
| kickswing | swing at 0.94 pitch, compared with 1.08 for the punch swing |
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
