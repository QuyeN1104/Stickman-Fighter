"""Encode and inspect an actual Unity-only capture; reject incomplete/silent output."""
from array import array
import hashlib
import json
import math
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'output/m6-m10'
data = dict(line.split('=', 1) for line in (OUT / 'demo-capture.txt').read_text().splitlines() if '=' in line)
assert data['status'] == 'Completed', data
assert all(data[key] == 'True' for key in ['saved', 'equipped', 'trainingHit', 'rematchReset']), data
assert data['matchResult'] in ['Results', 'Defeat'], data
folder = Path(data['folder']).resolve()
assert folder.parent == ROOT / 'Temp' and folder.name.startswith('OfflineDemo-')
frames, fps, rate, channels = (int(data[key]) for key in ['frames', 'fps', 'sampleRate', 'channels'])
assert len(list(folder.glob('frame-*.png'))) == frames
samples = array('f')
samples.frombytes((folder / 'game-audio.f32').read_bytes())
assert samples and all(math.isfinite(sample) for sample in samples)
peak = max(abs(sample) for sample in samples)
opening_peak = max(abs(sample) for sample in samples[:rate * channels * 4])
assert 0 < peak < 1 and opening_peak > 0, 'Capture is clipped or silent during the opening UI sequence'
video = OUT / 'offline-demonstration.mp4'
with (OUT / 'demo-encoder.log').open('w') as log:
    subprocess.run(['ffmpeg', '-y', '-framerate', str(fps), '-i', str(folder / 'frame-%06d.png'),
                    '-f', 'f32le', '-ar', str(rate), '-ac', str(channels), '-i', str(folder / 'game-audio.f32'),
                    '-vf', 'pad=ceil(iw/2)*2:ceil(ih/2)*2', '-c:v', 'libx264', '-preset', 'fast', '-crf', '21',
                    '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '128k', '-af', 'apad', '-shortest',
                    '-movflags', '+faststart', str(video)], stdout=log, stderr=subprocess.STDOUT, check=True)
probe = json.loads(subprocess.check_output(['ffprobe', '-v', 'error', '-show_streams', '-show_format',
                                           '-of', 'json', str(video)], text=True))
assert {stream['codec_type'] for stream in probe['streams']} >= {'audio', 'video'}
record = {'state': 'Completed', 'editorCaptureFps': fps, 'frames': frames,
          'durationSeconds': float(probe['format']['duration']), 'audioPeak': peak,
          'openingAudioPeak': opening_peak, 'audioSource': 'Unity AudioRenderer only; no desktop microphone/system capture',
          'captureConditions': 'Owned Editor run with headless focus simulated; preferences restored. Not a performance measurement.',
          'saved': True, 'equipped': True, 'authoredTrainingContact': True, 'matchResult': data['matchResult'],
          'resultAtSeconds': int(data['resultAtFrame']) / fps, 'rematchReset': True,
          'sha256': hashlib.sha256(video.read_bytes()).hexdigest()}
(OUT / 'demo-review.json').write_text(json.dumps(record, indent=2) + '\n')
print(json.dumps(record, indent=2))
