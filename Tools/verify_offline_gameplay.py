"""Authorized Editor smoke checks. Start an owned Play session before running.

Uses disposable saves, actual pointer handlers and buttons; does not establish
physical Android input, audio quality, usability or device performance.
"""
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else ROOT / 'output/offline-validation'
CLI = str(Path.home() / '.local/bin/unity')
RESULTS = []
PREFIX = '''
var g = UnityEngine.Object.FindFirstObjectByType<StickFighter.OfflineGameController>();
if (!UnityEditor.EditorApplication.isPlaying || g == null) throw new Exception("Start an owned offline Play session first.");
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
object Read(object owner, string name) => owner.GetType().GetField(name, flags).GetValue(owner);
object Call(object owner, string name, params object[] args) => owner.GetType().GetMethod(name, flags).Invoke(owner, args);
void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
var views = (System.Collections.Generic.Dictionary<string, GameObject>)Read(g, "views");
var e = (StickFighter.MoveEditorController)Read(g, "editor");
UnityEngine.UI.Button Button(string view, string name) => views[view].GetComponentsInChildren<UnityEngine.UI.Button>(true).First(b => b.name == name);
'''


def evaluate(name, code, wait=0):
    command = [CLI, 'command', 'script', 'eval', '--caller', 'plugin', '--skill',
               'unity-cli', '--project-path', str(ROOT), '--format', 'json', PREFIX + code]
    process = subprocess.run(command, cwd=ROOT, capture_output=True, text=True, timeout=60)
    envelope = json.loads(process.stdout)
    result = envelope.get('data', {}).get('result', {}) if envelope.get('data') else {}
    ok = envelope.get('success', False) and result.get('success', False)
    RESULTS.append({'check': name, 'passed': ok, 'result': result.get('result'),
                    'error': envelope.get('errors') or result.get('errorDetails')})
    OUTPUT.mkdir(parents=True, exist_ok=True)
    (OUTPUT / 'gameplay-results.json').write_text(json.dumps(RESULTS, indent=2))
    print(name, 'PASS' if ok else 'FAIL', result.get('result'), flush=True)
    if not ok:
        raise RuntimeError(process.stdout + process.stderr)
    if wait:
        clock = subprocess.run(command[:-1] + ['return UnityEngine.Time.fixedTime;'], cwd=ROOT,
                               capture_output=True, text=True, check=True, timeout=60)
        now = json.loads(clock.stdout)['data']['result']['result']
        condition = json.dumps({'member': 'UnityEngine.Time.fixedTime', 'op': 'greaterThan', 'value': now + wait})
        waited = subprocess.run([CLI, 'command', 'job', 'wait', '--caller', 'plugin', '--skill',
                                 'unity-cli', '--project-path', str(ROOT), '--format', 'json', '--',
                                 '--condition', condition, '--timeout', '30'], cwd=ROOT,
                                capture_output=True, text=True, check=True, timeout=45)
        assert json.loads(waited.stdout)['data']['result']['met'], 'Simulation did not advance'
    return result.get('result')


def run():
    evaluate('Single UI owner and disposable storage', '''
Require(UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length == 1, "Duplicate active Canvas");
g.Navigate("Home");
var directory = System.IO.Path.Combine(Application.temporaryCachePath, "OfflineSmoke-" + Guid.NewGuid().ToString("N"));
g.GetType().GetField("store", flags).SetValue(g, new StickFighter.MoveStore(directory));
Call(g, "ReloadLibrary");
g.Navigate("Training");
return new { directory, frame = Time.frameCount };
''', 1)
    evaluate('Feedback notice stays clear of combat controls', '''
var label = (TMPro.TextMeshProUGUI)Read(g, "notice");
var panel = (RectTransform)label.transform.parent;
Rect Bounds(RectTransform rect)
{
    var corners = new Vector3[4]; rect.GetWorldCorners(corners);
    return new Rect(corners[0], corners[2] - corners[0]);
}
foreach (var button in views["Training"].GetComponentsInChildren<UnityEngine.UI.Button>())
    Require(!Bounds(panel).Overlaps(Bounds(button.GetComponent<RectTransform>())), "Feedback covers " + button.name);
return true;
''')
    start = evaluate('Press right control', '''
var p = (StickFighter.PrototypeFighter)Read(g, "player");
Button("Training", "Button RIGHT").GetComponent<StickFighter.HeldControl>().OnPointerDown(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { pointerId = 7 });
return p.Position.x;
''', .6)
    evaluate('Move and cancel held input', f'''
var p = (StickFighter.PrototypeFighter)Read(g, "player");
Require(p.Position.x > {start!r}f + .1f, "Right control did not move the original controller");
Button("Training", "Button RIGHT").GetComponent<StickFighter.HeldControl>().OnCancel(new UnityEngine.EventSystems.BaseEventData(UnityEngine.EventSystems.EventSystem.current));
Require(!(bool)Read(g, "rightHeld"), "Canceled movement remained held");
return p.Position.ToString();
''')
    start = evaluate('Press left control', '''
var p = (StickFighter.PrototypeFighter)Read(g, "player");
Button("Training", "Button LEFT").GetComponent<StickFighter.HeldControl>().OnPointerDown(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { pointerId = 9 });
return p.Position.x;
''', .6)
    evaluate('Move left and release', f'''
var p = (StickFighter.PrototypeFighter)Read(g, "player");
Require(p.Position.x < {start!r}f - .1f, "Left control did not move player");
Button("Training", "Button LEFT").GetComponent<StickFighter.HeldControl>().OnPointerUp(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) {{ pointerId = 9 }});
return true;
''', .6)
    evaluate('Stop after release', '''
var p = (StickFighter.PrototypeFighter)Read(g, "player");
Require(Mathf.Abs(p.GetComponent<Rigidbody2D>().linearVelocity.x) < .1f,
    "Released movement did not stop: velocity=" + p.GetComponent<Rigidbody2D>().linearVelocity.x
    + ", leftHeld=" + Read(g, "leftHeld") + ", rightHeld=" + Read(g, "rightHeld"));
return true;
''')
    evaluate('Reset and jump control', '''
Button("Training", "Button RESET").onClick.Invoke();
return ((StickFighter.PrototypeFighter)Read(g, "player")).Health;
''', 1)
    evaluate('Press jump', '''
Button("Training", "Button JUMP").GetComponent<StickFighter.HeldControl>().OnPointerDown(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { pointerId = 8 });
return true;
''', .2)
    evaluate('Jump and pause release', '''
var p = (StickFighter.PrototypeFighter)Read(g, "player");
Require(p.Position.y > 1.2f, "Jump control did not lift player");
g.Navigate("Pause");
Require(Time.timeScale == 0 && !(bool)Read(g, "jumpHeld"), "Pause did not release input");
g.Navigate("Back");
Require(Time.timeScale == 1 && (string)Read(g, "current") == "Training", "Resume failed");
g.Navigate("Home");
e.Open(StickFighter.MoveFactory.Punch()); Call(e, "SetTool", 1); g.Navigate("SimpleEditor");
return true;
''')
    evaluate('Template editor Back exits without a navigation loop', '''
g.Navigate("Home"); g.Navigate("Templates");
Button("Templates", "Back from create").onClick.Invoke();
Require((string)Read(g, "current") == "Home", "Template Cancel did not return home");
g.Navigate("Templates");
Button("Templates", "Create selected type").onClick.Invoke();
Require((string)Read(g, "current") == "SimpleEditor" && !e.IsDirty, "Template did not open a clean draft");
Button("SimpleEditor", "Button < Back").onClick.Invoke();
Require((string)Read(g, "current") == "Home", "Clean template draft did not return home");
g.Navigate("Back");
Require((string)Read(g, "current") == "Home", "Back reopened the exited editor");
g.Navigate("Templates");
Button("Templates", "Create selected type").onClick.Invoke();
Button("SimpleEditor", "Button + Frame").onClick.Invoke();
Require(e.IsDirty, "Adding a frame did not mark the draft dirty");
g.Navigate("Back");
Require((string)Read(g, "current") == "UnsavedDialog", "Dirty template draft did not ask before leaving");
Button("UnsavedDialog", "Button KEEP EDITING").onClick.Invoke();
Require((string)Read(g, "current") == "SimpleEditor" && e.IsDirty, "Keep Editing lost the draft");
g.Navigate("Back");
Button("UnsavedDialog", "Button DISCARD").onClick.Invoke();
Require((string)Read(g, "current") == "Home", "Discard did not return home");
g.Navigate("Library");
Call(g, "OpenDraft", StickFighter.MoveFactory.Punch());
g.Navigate("Back");
Require((string)Read(g, "current") == "Library", "Library editor did not return to Customize Fighter");
g.Navigate("Back");
Require((string)Read(g, "current") == "Home", "Library Back reopened the exited editor");
g.Navigate("SimpleEditor");
return true;
''')
    evaluate('Joint handle drag, undo and redo', '''
var handle = views["SimpleEditor"].transform.Find("PoseCanvas/Right wrist Handle").GetComponent<RectTransform>();
var drag = handle.GetComponent<StickFighter.MoveEditorDrag>();
Require(views["SimpleEditor"].transform.Find("Floating Pose Tools/Button Rotate").GetComponent<UnityEngine.UI.Image>().color == (Color)new Color32(255,232,59,255), "Default Rotate tool is not highlighted");
Canvas.ForceUpdateCanvases();
var hitData = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, handle.TransformPoint(handle.rect.center)) };
var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
UnityEngine.EventSystems.EventSystem.current.RaycastAll(hitData, hits);
Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<StickFighter.MoveEditorDrag>() == drag, "Another UI element blocks the wrist handle");
var before = JsonUtility.ToJson(e.Snapshot());
var position = (Vector2)handle.position;
var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { pointerId = 3, position = position };
drag.OnPointerDown(data); drag.OnPointerUp(data);
Require(JsonUtility.ToJson(e.Snapshot()) == before, "Tap changed pose");
drag.OnPointerDown(data); data.position = position + new Vector2(75, 40); drag.OnDrag(data); drag.OnPointerUp(data);
var changed = JsonUtility.ToJson(e.Snapshot());
Require(changed != before && e.IsDirty, "Joint drag did not edit pose");
Call(e, "Undo"); Require(JsonUtility.ToJson(e.Snapshot()) == before && !e.IsDirty, "Undo did not restore pose/dirty state");
Call(e, "Redo"); Require(JsonUtility.ToJson(e.Snapshot()) == changed && e.IsDirty, "Redo did not restore pose");
return true;
''')
    evaluate('Reach-limited IK and timeline timing', '''
Call(e, "SetTool", 2);
Require(views["SimpleEditor"].transform.Find("Floating Pose Tools/Button IK").GetComponent<UnityEngine.UI.Image>().color == (Color)new Color32(255,232,59,255), "IK tool is not highlighted");
var handle = views["SimpleEditor"].transform.Find("PoseCanvas/Right wrist Handle").GetComponent<RectTransform>();
var drag = handle.GetComponent<StickFighter.MoveEditorDrag>();
var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { pointerId = 4, position = handle.position };
drag.OnPointerDown(data); data.position += new Vector2(2000,1000); drag.OnDrag(data); drag.OnPointerUp(data);
Require(StickFighter.MoveValidator.Validate(e.Snapshot()) == null, "Unreachable IK corrupted the pose");
var points = (Vector2[])Read(e, "points");
Require(Mathf.Abs(Vector2.Distance(points[4], points[5]) - new Vector2(.12f,-.5f).magnitude) < .001f, "IK changed forearm length");
var timing = (TMPro.TMP_InputField)Read(e, "timeInput");
timing.onEndEdit.Invoke("0.18");
Require(StickFighter.MoveValidator.Validate(e.Snapshot()) == null, "Timing edit corrupted the timeline");
var snapshot = JsonUtility.ToJson(e.Snapshot());
timing.onEndEdit.Invoke("NaN");
Require(JsonUtility.ToJson(e.Snapshot()) == snapshot, "Invalid timing changed draft");
return true;
''')
    evaluate('Test draft snapshot and return', '''
Call(g, "TestDraft");
var draft = e.Snapshot(); var test = (StickFighter.MoveDefinition)Read(g, "testMove");
Require(!object.ReferenceEquals(test, draft) && JsonUtility.ToJson(test) == JsonUtility.ToJson(draft), "Test snapshot differs");
var draftButton = Button("Training", "Button EDIT MOVE");
Require(draftButton.gameObject.activeInHierarchy && draftButton.GetComponentInChildren<TMPro.TextMeshProUGUI>().text.Contains(draft.name), "Draft control missing");
var slotA = (StickFighter.MoveDefinition)Read(g, "slotA");
Require(Button("Training", "Button A  /  JAB").GetComponentInChildren<TMPro.TextMeshProUGUI>().text.StartsWith("Skill 1 · ") && Button("Training", "Button A  /  JAB").GetComponentInChildren<TMPro.TextMeshProUGUI>().text.EndsWith("\n" + slotA.name), "Draft replaced slot A");
if (test.kind != StickFighter.MoveKind.Guard)
{
    draftButton.onClick.Invoke();
    var fighter = Read(g, "player");
    var played = (StickFighter.MoveDefinition)(Read(fighter, "attack") ?? Read(fighter, "pending"));
    Require(played != null && JsonUtility.ToJson(played) == JsonUtility.ToJson(test), "Draft button did not execute the draft");
}
Button("Training", "Button HOME").onClick.Invoke();
Require((string)Read(g, "current") == "SimpleEditor" && e.IsDirty && JsonUtility.ToJson(e.Snapshot()) == JsonUtility.ToJson(draft), "Test lost draft or return route");
g.Navigate("Training");
Require(!draftButton.gameObject.activeSelf && Read(g, "testMove") == null, "Normal Training exposed a draft");
Button("Training", "Button HOME").onClick.Invoke();
Require((string)Read(g, "current") == "Home", "Normal Training opened the editor");
g.Navigate("SimpleEditor");
g.Navigate("Back"); Require((string)Read(g, "current") == "UnsavedDialog", "Missing unsaved prompt");
Button("UnsavedDialog", "Button KEEP EDITING").onClick.Invoke();
Call(g, "OpenSave");
var save = views["SimpleEditor"].transform.parent.Find("Save move overlay");
save.GetComponentInChildren<TMPro.TMP_InputField>().text = "Smoke <Punch>";
save.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.name == "Confirm save").onClick.Invoke();
Require((string)Read(g, "current") == "Library" && !e.IsDirty, "Save did not open library");
var saved = e.Snapshot(); Require((bool)Call(g, "SaveBinding", 0, saved.id), "Assigning the saved move failed"); Call(g, "ReloadLibrary");
Require(((StickFighter.MoveDefinition)Read(g, "slotA")).id == saved.id, "Equip/reload lost binding");
return saved.name;
''')
    evaluate('Match actors, pause, rematch and cleanup', '''
g.Navigate("Battle");
Require(UnityEngine.Object.FindObjectsByType<StickFighter.PrototypeFighter>(FindObjectsSortMode.None).Length == 2, "Match actor count");
g.Navigate("Pause"); g.Navigate("Back");
Call(g, "StartMatch", false);
Require(((StickFighter.PrototypeFighter)Read(g, "player")).Health == StickFighter.FighterVitals.MaxHealth, "Rematch health");
g.Navigate("Home");
Require(UnityEngine.Object.FindObjectsByType<StickFighter.PrototypeFighter>(FindObjectsSortMode.None).Length == 0 && Time.timeScale == 1, "Exit left active actors or pause");
return true;
''')


if __name__ == '__main__':
    try:
        run()
    finally:
        evaluate('Release controls and return Home', 'g.Navigate("Home"); return Time.timeScale == 1;')
