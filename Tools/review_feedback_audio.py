"""Inspect the existing candidate WAV pack and make a labeled listening sequence."""
from array import array
import hashlib
import json
import math
from pathlib import Path
import sys
import wave

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'Assets/StickFighter/Audio/Resources/StickFighterAudio'
OUT = ROOT / 'output/m6-m10/audio'
OUT.mkdir(parents=True, exist_ok=True)
clips = []
sequence = array('h')
silence = array('h', [0]) * 11025
for path in sorted(SOURCE.glob('*.wav')):
    with wave.open(str(path)) as wav:
        assert (wav.getnchannels(), wav.getsampwidth(), wav.getframerate()) == (1, 2, 22050), path
        samples = array('h', wav.readframes(wav.getnframes()))
    if sys.byteorder != 'little':
        samples.byteswap()
    assert samples and samples[0] == samples[-1] == 0, path
    peak = max(abs(sample) for sample in samples) / 32768
    assert 0 < peak <= .321, (path, peak)
    clips.append({'cue': path.stem, 'startSeconds': len(sequence) / 22050,
                  'durationSeconds': len(samples) / 22050, 'peak': peak,
                  'rms': math.sqrt(sum(sample * sample for sample in samples) / len(samples)) / 32768,
                  'sha256': hashlib.sha256(path.read_bytes()).hexdigest()})
    sequence.extend(samples)
    sequence.extend(silence)
assert len(clips) == 18
peak = max(clip['peak'] for clip in clips)
# Current GameFeedback limits: eight voices at .25 gain and one music source at .65.
bound = peak * (8 * .25 + .65)
assert bound < 1
report = {'clips': clips, 'fullSliderPeakBound': bound, 'assumptions':
          'Eight SFX voices at .25 and one music source at .65, every slider at 1. Source-peak bound, not a device listening verdict.',
          'listeningApproved': False}
(OUT / 'source-audio-review.json').write_text(json.dumps(report, indent=2) + '\n')
if sys.byteorder != 'little':
    sequence.byteswap()
with wave.open(str(OUT / 'listening-sequence.wav'), 'wb') as wav:
    wav.setparams((1, 2, 22050, 0, 'NONE', 'not compressed'))
    wav.writeframes(sequence.tobytes())
(OUT / 'README.md').write_text('# Audio listening review\n\nOriginal project-generated source clips, in this order. Each clip has a half-second gap after it. This is an audition sequence, not a recording of game output.\n\n'
    + '\n'.join(f"- {clip['startSeconds']:.2f}s — {clip['cue']} ({clip['durationSeconds']:.2f}s)" for clip in clips)
    + '\n\nReview clarity, music/impact balance, loop seams and comfort on device speakers/headphones. The source checks and conservative peak bound do not approve subjective audio quality.\n')
print(f'PASS: {len(clips)} clips; full-slider source peak bound {bound:.3f}. Listening sequence prepared.')
