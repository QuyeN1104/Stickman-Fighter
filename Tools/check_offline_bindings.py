from pathlib import Path
import re
scene=Path('Assets/StickFighter/Scenes/OfflineGame.unity').read_text()
objects={}; transforms={}; parents={}
for match in re.finditer(r'^--- !u!(\d+) &(-?\d+)\n(.*?)(?=^--- !u!|\Z)',scene,re.M|re.S):
    kind, ident, body=match.groups(); ident=int(ident)
    if kind=='1':
        name=re.search(r'^  m_Name: ?(.*)$',body,re.M).group(1)
        if name.startswith("'"):name=name[1:-1].replace("''", "'")
        objects[ident]=name
    elif kind in ('4','224'):
        transforms[ident]=int(re.search(r'm_GameObject: \{fileID: (-?\d+)',body).group(1))
        parents[ident]=int(re.search(r'm_Father: \{fileID: (-?\d+)',body).group(1))
children={}
for transform,parent in parents.items():children.setdefault(parent,[]).append(transform)
names={t:objects[g] for t,g in transforms.items()}
def find(root,name):
    for child in children.get(root,[]):
        if names[child]==name:return child
        result=find(child,name)
        if result is not None:return result
    return None
count=0
def require(screen,path,direct=False):
    global count
    root=next(t for t,n in names.items() if n==screen)
    if direct:
        for part in path.split('/'):
            root=next((t for t in children.get(root,[]) if names[t]==part),None)
            assert root is not None,(screen,path,part)
    else:assert find(root,path) is not None,(screen,path)
    count+=1
source=Path('Assets/StickFighter/Presentation/OfflineGameController.cs').read_text()
for screen,name in re.findall(r'Bind\("([^"]+)", "([^"]+)"',source): require(screen,name)
for screen,path in re.findall(r'BindAt\("([^"]+)", "([^"]+)"',source):require(screen,path,True)
for screen,name in re.findall(r'Find\(views\["([^"]+)"\]\.transform, "([^"]+)"',source):require(screen,name)
editor=Path('Assets/StickFighter/Presentation/MoveEditorController.cs').read_text()
for name in re.findall(r'Bind\((?:screen|inspector), "([^"]+)"',editor):require('SimpleEditor','Button '+name)
for name in ['Head','Neck','Left elbow','Left wrist','Right elbow','Right wrist','Root','Left knee','Left ankle','Right knee','Right ankle']:require('SimpleEditor','PoseCanvas/'+name+' Handle',True)
for i in range(1,6):require('SimpleEditor','Frame '+str(i)+'/Button ',True)
for screen in ['Training','Battle']:
    for button in ['LEFT','RIGHT','JUMP','A  /  JAB','B  /  KICK']:require(screen,'Button '+button)
for name in ['Master volume','Music','Sound effects']:require('Settings','Slider '+name)
for name in ['Mute all audio','Camera shake','Reduced motion']:require('Settings','Toggle '+name)
print('Passed',count,'serialized UI binding checks outside Unity.')
