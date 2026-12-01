# Game audio

Unity loads live clips by basename from `Resources/StickFighterAudio`. Keep one audio file
per basename and preserve its `.meta` when replacing it in place.

The supplied MP3s were converted to mono 16-bit WAV at 44.1 kHz. Longer files with
silence or multiple takes were trimmed to a single cue. The converted clips have
short fades and an approximately −8 dBFS peak.

| Supplied file | Installed clip |
| --- | --- |
| back.mp3, play.mp3, jump.mp3, land.mp3, dummy.mp3, ko.mp3, victory.mp3 | Same basename as WAV |
| choice.mp3 | select.wav |
| itemequip.mp3 | equip.wav |
| IA_01_punch-light_core_48k24.wav | hit.wav |
| IA_02_punch-heavy_core_48k24.wav | strongpunch.wav |
| punch.mp3 | stronghit.wav, the kick impact |
| dash.wav, block.wav | Same filename, converted from 24-bit to 16-bit WAV |
| defeat.wav | Supplied WAV used in place |
| bgmusic.mp3 | menu_loop.mp3 |
| fightingmusic.mp3 | battle_loop.mp3 |

The [original audio generator](generate_audio.py) writes its candidate WAVs to
`output/generated-stickfighter-audio` when run with Python 3. The live clips stay
in Resources.

| Files | Use |
| --- | --- |
| menu_loop.mp3 | Menu background music, looped and streamed |
| battle_loop.mp3 | Match and Training background music, looped and streamed |
| select, back, confirm, error | Button and navigation feedback |
| frame, play, save, equip | Editor and library actions, with Equip also played after a successful shop purchase |
| jump, land, swing | Executed movement/attack events, including misses |
| dash | A separate teleport cue at the start of a dash |
| hit, strongpunch, stronghit | Normal punch, punch dealing at least 15 HP of damage, and kick impact |
| dummy, block, ko | Light punch on the dummy, protected hit, and knockout |
| victory, defeat | Actual match outcomes |

The runtime also accepts these explicit reuse aliases; they do not allocate extra clips:

| Semantic event | Clip and variation |
| --- | --- |
| step | land at reduced gain; alternating 0.96/1.04 pitch; 220 ms minimum interval |
| ready | confirm, once at the start transition |
| kickswing | swing at 0.94 pitch, compared with 1.08 for the punch swing |
| hurt | error at 1.2 pitch, with a 180 ms minimum interval |

`GameFeedback` owns one music source, eight non-spatial SFX sources and eight reused
line-renderer effects. Repeated cues are rate limited; full voice capacity drops a
new cue instead of allocating more sources. Master/Music/SFX/mute preferences and
optional shake and Reduced Motion are saved through PlayerPrefs. Shake defaults off;
Reduced Motion defaults on and suppresses shake/swing arcs and effect expansion.
Dash rings fade at both ends of the movement, with fixed geometry in Reduced Motion.
Hit stars remain readable with fixed geometry and a brief fade. `Flash(victim)` tints
up to two cached fighters briefly and restores each original sprite color on expiry
or cleanup. Gameplay effects
freeze while paused; navigation/reset clears effects and active SFX. One active
AudioListener must be supplied by the production scene.

The synthetic sounds and short musical phrases are implementation candidates.
Device playback, loudness, loop seams, clipping/masking and subjective quality still
need user-authorized listening/playtest review. They are not an approved final mix
or a replacement for the milestone's required audio evidence.
