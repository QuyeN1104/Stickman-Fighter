"""Inspect a packaged APK candidate without installing it or running Unity."""
import hashlib
import json
from pathlib import Path
import sys
import zipfile


def sha256(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def check(report_path):
    report = json.loads(report_path.read_text())
    assert report['result'] == 'Succeeded', report.get('error', report['result'])
    assert report['gameplayValidated'] is False, 'Packaging does not establish gameplay acceptance'
    assert report['developmentBuild'] is True
    assert report['scene'] == 'Assets/UIReview/Scenes/UIReview.unity'
    apk = report_path.parent / Path(report['apk']).name
    assert sha256(apk) == report['apkSha256'], 'APK differs from its build report'
    with zipfile.ZipFile(apk) as archive:
        names = set(archive.namelist())
        assert 'AndroidManifest.xml' in names
        assert 'classes.dex' in names
        assert any(name.startswith('lib/arm64-v8a/') and name.endswith('.so') for name in names)
        assert archive.testzip() is None, 'APK contains a corrupt ZIP member'
    for relative in ['PLAY_GUIDE.md', 'ACCEPTANCE_CHECKLIST.md', 'Credits/LilitaOne-OFL.txt',
                     'Credits/LiberationSans-OFL.txt', 'Credits/ASSET_MANIFEST.md',
                     'Credits/AUDIO_PROVENANCE.md', 'ExampleMoves/power-punch.json',
                     'ExampleMoves/rocket-kick.json']:
        assert (report_path.parent / relative).is_file(), relative
    assert report['sources'], 'Missing source snapshot'
    assert len({source['path'] for source in report['sources']}) == len(report['sources'])
    assert all(len(source['sha256']) == 64 for source in report['sources'])
    print(f'PASS: APK integrity and handover files ({apk.stat().st_size:,} bytes).')
    print('Gameplay, installation, audio quality and performance remain unvalidated.')


if __name__ == '__main__':
    if len(sys.argv) != 2:
        raise SystemExit('Usage: python3 Tools/check_android_candidate.py Builds/Android/StickFighter.build.json')
    check(Path(sys.argv[1]))
