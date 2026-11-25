"""Build the requested review handover without SDK work or an APK claim."""
import hashlib
import json
from pathlib import Path
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'output/m6-m10'
baseline = '5e4ee2c'
revision = subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=ROOT, text=True).strip()
files = [ROOT / 'Assets/StickFighter/README.md']
files += [ROOT / 'Docs/Design-v2' / name for name in ['PLAY_GUIDE.md', 'ACCEPTANCE_CHECKLIST.md',
          'USER_PLAYTEST.md', 'TWO_WEEK_SCHEDULE.md', 'OFFLINE_IMPLEMENTATION.md',
          'OFFLINE_VALIDATION.md', 'ASSET_MANIFEST.md']]
files += sorted((ROOT / 'Docs/Design-v2/examples').glob('*.json'))
files += [OUT / name for name in ['README.md', 'offline-demonstration.mp4', 'demo-review.json',
          'editmode-results.json', 'preview-tests.json', 'preview-save-copy.json', 'gameplay-results.json',
          'control-release.jsonl', 'feedback-lifecycle.jsonl', 'soak-summary.json', 'soak-status.txt', 'soak-frames.csv']]
files += [OUT / 'audio' / name for name in ['README.md', 'listening-sequence.wav', 'source-audio-review.json']]
files += [ROOT / 'Assets/UIReview/Art/OFL.txt', ROOT / 'Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt',
          ROOT / 'Assets/StickFighter/Audio/README.md']
files += [ROOT / 'Assets/StickFighter/Audio/generate_audio.py']
files += [ROOT / 'Tools' / name for name in ['verify_offline_gameplay.py', 'verify_control_release.cs',
          'verify_feedback_lifecycle.cs', 'verify_offline_feedback.cs', 'soak_offline_candidate.cs',
          'summarize_offline_soak.py', 'review_feedback_audio.py', 'capture_offline_demo.cs', 'encode_offline_demo.py']]
for path in files:
    assert path.is_file(), path
demo = json.loads((OUT / 'demo-review.json').read_text())
soak = json.loads((OUT / 'soak-summary.json').read_text())
assert demo['state'] == 'Completed' and soak['durationSeconds'] >= 600
patch = subprocess.check_output(['git', 'diff', baseline, '--',
    'Assets/UIReview/Runtime/UiReviewSafeArea.cs',
    'Assets/StickFighter/Presentation/OfflineGameController.cs',
    ':(glob)Assets/StickFighter/Presentation/OfflineGameController.*.cs',
    ':(glob)Assets/StickFighter/Presentation/OfflineGameController.*.cs.meta'], cwd=ROOT)
manifest = {'sourceRevision': revision, 'baselineForPatch': baseline,
            'workingTreeDirty': bool(subprocess.check_output(['git', 'status', '--porcelain'], cwd=ROOT).strip()),
            'artifactType': 'Editor candidate review pack, not an installable Android game',
            'androidPackaging': 'Deferred by user request', 'allMilestonesAccepted': False,
            'remainingGates': ['Physical-device input/storage/performance', 'Listening approval', 'Three unfamiliar-user playtests'],
            'files': [{'path': str(path.relative_to(ROOT)), 'sha256': hashlib.sha256(path.read_bytes()).hexdigest()}
                      for path in files]}
readme = '''# Stick Fighter — offline candidate handover

Open the existing project in Unity 6000.3.16f1, open Assets/UIReview/Scenes/UIReview.unity and press Play.
This archive is a review pack and scoped source patch for that project, not a standalone Unity project or an APK.
The source patch targets baseline 5e4ee2c. The original workspace contains additional user changes; retain them.

Review output/m6-m10/README.md, the actual gameplay video, labeled audio sequence and validation evidence.
Use Docs/Design-v2/PLAY_GUIDE.md for controls and Docs/Design-v2/USER_PLAYTEST.md for remaining human review.
Retain both bundled font licenses and the asset manifest with redistribution.

SDK/APK work remains deferred. Physical-device acceptance, subjective listening approval and three-user usability
remain open. Editor data must not be presented as proof of universal Android compatibility or performance.
'''
archive = OUT / 'StickFighter-offline-review.zip'
with zipfile.ZipFile(archive, 'w', compression=zipfile.ZIP_DEFLATED) as bundle:
    for path in files:
        bundle.write(path, path.relative_to(ROOT))
    bundle.writestr('START_HERE.md', readme)
    bundle.writestr('Source/changes.patch', patch)
    bundle.writestr('MANIFEST.json', json.dumps(manifest, indent=2) + '\n')
with zipfile.ZipFile(archive) as bundle:
    assert bundle.testzip() is None
    for item in manifest['files']:
        assert hashlib.sha256(bundle.read(item['path'])).hexdigest() == item['sha256']
digest = hashlib.sha256(archive.read_bytes()).hexdigest()
(OUT / 'StickFighter-offline-review.zip.sha256').write_text(digest + '  ' + archive.name + '\n')
(OUT / 'handover-manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
print(f'PASS: {archive.name}, {archive.stat().st_size:,} bytes; archive integrity and {len(files)} file hashes checked.')
