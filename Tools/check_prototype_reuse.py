"""Static regression checks; does not load Unity or execute gameplay."""
from pathlib import Path
import re
import subprocess

root = Path(__file__).resolve().parents[1]
source = root / 'Assets/Scripts/StickmanController.cs'
original = subprocess.check_output(
    ['git', 'show', '4bdc348:Assets/Scripts/StickmanController.cs'], cwd=root, text=True)
current = '\n'.join(path.read_text() for path in [source, *sorted(source.parent.glob('StickmanController.*.cs'))])

def method(text, name):
    pattern = r'^    private (?:static )?[\w<>,.\[\]?]+\s+' + name + r'\(.*?^    \}'
    result = re.search(pattern, text, re.M | re.S)
    assert result is not None, name
    return result.group(0)

# Round 1 deliberately updates gait, knee solving, and hit response.
# Keep protecting the unrelated jump, native kick, rig construction, terrain, and mirror behavior.
methods = ['LaunchJump', 'ChangeFacing', 'ConfigureHands', 'SampleContact']
for name in methods:
    assert method(original, name) == method(current, name), 'Original behavior changed: ' + name

# Turning still uses the previously approved intent-driven gate.
assert '        UpdateFacing(dt);' in method(current, 'AnimatePose')
assert 'if (!redirect || actionTime > 0f || IsHitReacting) return;' in method(current, 'UpdateFacing')

prefab = (root / 'Assets/StickFighter/Content/PrototypeFighter.prefab').read_text()
# Retained tuning from the retired source scene; the prefab is now the authoring source.
for field, expected in {'moveSpeed': '2.4', 'jumpSpeed': '11', 'm_GravityScale': '3', 'm_Constraints': '4'}.items():
    pattern = r'^  ' + field + r': (.*)$'
    assert re.search(pattern, prefab, re.M).group(1) == expected, field
assert '  externalControl: 1' in prefab
controller_guid = re.search(r'guid: (\w+)', Path(str(source) + '.meta').read_text()).group(1)
assert 'guid: ' + controller_guid in prefab
scene = (root / 'Assets/UIReview/Scenes/UIReview.unity').read_text()
for name in ['OfflineSceneIsolation', 'PrototypeFighter']:
    meta = (root / ('Assets/StickFighter/Presentation/' + name + '.cs.meta')).read_text()
    guid = re.search(r'guid: (\w+)', meta).group(1)
    assert 'guid: ' + guid in (scene if name == 'OfflineSceneIsolation' else prefab), name
print('Passed: 4 unrelated prototype methods preserved; intent-driven facing, round-1 walk speed, jump tuning and UI isolation retained. No Unity execution.')
