"""Static regression checks; does not load Unity or execute gameplay."""
from pathlib import Path
import re
import subprocess

root = Path(__file__).resolve().parents[1]
source = root / 'Assets/Scripts/StickmanController.cs'
original = subprocess.check_output(
    ['git', 'show', '4bdc348:Assets/Scripts/StickmanController.cs'], cwd=root, text=True)
current = source.read_text()

def method(text, name):
    pattern = r'^    private [^\n]*\b' + name + r'\(.*?^    \}'
    result = re.search(pattern, text, re.M | re.S)
    assert result is not None, name
    return result.group(0)

methods = ['FixedUpdate', 'LaunchJump', 'AnimateKick', 'ChangeFacing',
           'SolveLimb', 'ConfigureSkin', 'ConfigureChest', 'ConfigureHands', 'SampleContact']
for name in methods:
    assert method(original, name) == method(current, name), 'Original behavior changed: ' + name

# The approved turn fix replaces only the old animation/velocity gate, not locomotion or pose solving.
expected_animation, replacements = re.subn(
    r'        bool redirect =.*?(?=        leftLeg.localPosition)',
    '        UpdateFacing(dt);\n', method(original, 'AnimatePose'), count=1, flags=re.S)
assert replacements == 1
assert method(current, 'AnimatePose') == expected_animation, 'Unrelated pose animation changed'

prefab = (root / 'Assets/StickFighter/Content/PrototypeFighter.prefab').read_text()
# Retained tuning from the retired source scene; the prefab is now the authoring source.
for field, expected in {'moveSpeed': '6', 'jumpSpeed': '11', 'm_GravityScale': '3', 'm_Constraints': '4'}.items():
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
print('Passed: 9 original movement/animation methods unchanged; AnimatePose differs only in the approved turning gate; prefab tuning and UI isolation preserved. No Unity execution.')
