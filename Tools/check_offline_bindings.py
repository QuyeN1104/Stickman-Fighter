from pathlib import Path
import re
import ast
root_path = Path(__file__).resolve().parents[1]
scene = (root_path / 'Assets/UIReview/Scenes/UIReview.unity').read_text()
models = {}
for prefab in (root_path / 'Assets/UIReview/Prefabs').glob('*.prefab'):
    metadata = Path(str(prefab) + '.meta').read_text()
    guid = re.search(r'guid: (\w+)', metadata).group(1)
    assert 'guid: ' + guid in scene, 'UI scene must retain its screen prefab: ' + prefab.stem
    objects = {}; transforms = {}; parents = {}
    for match in re.finditer(r'^--- !u!(\d+) &(-?\d+)\n(.*?)(?=^--- !u!|\Z)', prefab.read_text(), re.M | re.S):
        kind, ident, body = match.groups(); ident = int(ident)
        if kind == '1':
            name = re.search(r'^  m_Name: ?(.*)$', body, re.M).group(1)
            if name.startswith("'"): name = name[1:-1].replace("''", "'")
            elif name.startswith('"'): name = ast.literal_eval(name)
            objects[ident] = name
        elif kind in ('4', '224'):
            transforms[ident] = int(re.search(r'm_GameObject: \{fileID: (-?\d+)', body).group(1))
            parents[ident] = int(re.search(r'm_Father: \{fileID: (-?\d+)', body).group(1))
    children = {}
    for transform, parent in parents.items(): children.setdefault(parent, []).append(transform)
    names = {t: objects[g] for t, g in transforms.items()}
    models[prefab.stem] = (names, children)
def find(root, name, names, children):
    for child in children.get(root, []):
        if names[child] == name: return child
        result = find(child, name, names, children)
        if result is not None: return result
    return None
count=0
def require(screen,path,direct=False):
    global count
    names, children = models[screen]
    root = next(t for t, n in names.items() if n == screen)
    if direct:
        for part in path.split('/'):
            root = next((t for t in children.get(root, []) if names[t] == part), None)
            assert root is not None, (screen, path, part)
    else: assert find(root, path, names, children) is not None, (screen, path)
    count+=1
def controller_source(name):
    directory = root_path / 'Assets/StickFighter/Presentation'
    files = [directory / (name + '.cs'), *sorted(directory.glob(name + '.*.cs'))]
    return '\n'.join(path.read_text() for path in files)

source=controller_source('OfflineGameController')
optional_finds={'Button Preview error state','Button RESUME PREVIEW','Button Preview defeat'}
for screen,name in re.findall(r'Bind\("([^"]+)", "([^"]+)"',source): require(screen,name)
for screen,path in re.findall(r'BindAt\("([^"]+)", "([^"]+)"',source):require(screen,path,True)
for screen,name in re.findall(r'Find\(views\["([^"]+)"\]\.transform, "([^"]+)"',source):
    if name not in optional_finds: require(screen,name)
editor=controller_source('MoveEditorController')
for name in re.findall(r'Bind\((?:screen|inspector), "([^"]+)"',editor):require('SimpleEditor','Button '+name)
for name in ['Head','Neck','Left elbow','Left wrist','Right elbow','Right wrist','Root','Left knee','Left ankle','Right knee','Right ankle']:require('SimpleEditor','PoseCanvas/'+name+' Handle',True)
for i in range(1,6):require('SimpleEditor','Frame '+str(i)+'/Button ',True)
for screen in ['Training','Battle']:
    for button in ['LEFT','RIGHT','JUMP','A  /  JAB','B  /  KICK']:require(screen,'Button '+button)
for name in ['Master volume','Music','Sound effects']:require('Settings','Slider '+name)
for name in ['Mute all audio','Camera shake','Reduced motion']:require('Settings','Toggle '+name)
for path in ['START FRESH/Content/Button OPEN ADVANCED  >',
             'START FRESH/Content/Text START FRESH',
             'START FRESH/Content/Badge ADVANCED/Text ADVANCED',
             'START FRESH/Content/Text Your character. Your poses. Your timeline.']:
    require('Templates', path, True)
for name in ['SlotA', 'SlotB', 'Text A  ·  Quick jab', 'Text B  ·  Front kick']:
    require('Library', 'TrainingLoadout/' + name, True)
print('Passed',count,'UI prefab binding checks and canonical scene references outside Unity.')
