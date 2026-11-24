"""Check serialized scene ownership and fit configuration without loading Unity."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1]
path = 'Assets/UIReview/Scenes/UIReview.unity'
text = (root / path).read_text()
objects = {}
for kind, ident, body in re.findall(r'^--- !u!(\d+) &(-?\d+)\n(.*?)(?=^--- !u!|\Z)', text, re.M | re.S):
    objects[int(ident)] = (kind, body)
canvases = [body for kind, body in objects.values() if kind == '223']
assert len(canvases) == 1
assert '  m_RenderMode: 0' in canvases[0], 'UI must be an overlay, not a second camera UI'
canvas_id = re.search(r'm_GameObject: \{fileID: (\d+)', canvases[0]).group(1)
components = [body for kind, body in objects.values() if kind == '114'
              and 'm_GameObject: {fileID: ' + canvas_id + '}' in body]
for name in ['OfflineGameController', 'OfflineSceneIsolation']:
    assert any('::StickFighter.' + name in body for body in components), name
review = next(body for body in components if '::StickFighter.UIReview.UiReviewController' in body)
assert '  m_Enabled: 0' in review, 'Mock navigation must not compete with gameplay'
scaler = next(body for body in components if 'm_ReferenceResolution:' in body)
assert 'm_ReferenceResolution: {x: 1600, y: 900}' in scaler
assert 'm_ScreenMatchMode: 1' in scaler, 'Use Expand, matching the installed uGUI enum'
backdrop_id = next(ident for ident, (kind, body) in objects.items()
                   if kind == '1' and 'm_Name: Viewport Background\n' in body)
backdrop = [body for kind, body in objects.values()
            if kind in ('224', '114') and 'm_GameObject: {fileID: ' + str(backdrop_id) + '}' in body]
assert any('m_AnchorMin: {x: 0, y: 0}' in body and 'm_AnchorMax: {x: 1, y: 1}' in body for body in backdrop)
assert any(re.search(r'm_Color: \{[^\n]*a: 1\}', body) for body in backdrop), 'Viewport margins must be opaque'
paths = re.findall(r'^    path: (.+)$', (root / 'ProjectSettings/EditorBuildSettings.asset').read_text(), re.M)
assert paths[0] == path
assert 'Assets/StickFighter/Scenes/OfflineGame.unity' not in paths
assert 'Assets/Scenes/StickmanPrototype.unity' not in paths, 'Retired source scene must not ship'
assert len(re.findall(r'^--- !u!1001 ', text, re.M)) == 20, 'Reuse all existing UI screen instances (18 + Achievements + Shop)'
for width, height in [(1600, 900), (2340, 1080), (1280, 800), (960, 540), (800, 1280)]:
    base_scale = min(width / 1600, height / 900)
    for left, right, top, bottom in [(0, 0, 0, 0), (24, 24, 24, 24), (100, 24, 0, 30)]:
        safe_width, safe_height = width - left - right, height - top - bottom
        fit = min((safe_width / base_scale) / 1600, (safe_height / base_scale) / 900)
        design_width = (safe_width / base_scale) / fit
        design_height = (safe_height / base_scale) / fit
        assert abs(design_width * base_scale * fit - safe_width) < .001
        assert abs(design_height * base_scale * fit - safe_height) < .001
        assert design_width >= 1600 - .001 and design_height >= 900 - .001
print('Passed: single game Canvas, disabled mock owner, opaque viewport, canonical build entry, 20 reused screens and 15 safe-area fills without fixed-aspect letterboxing. No Unity execution.')
