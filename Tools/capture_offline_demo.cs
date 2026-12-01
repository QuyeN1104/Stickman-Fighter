// Opt-in Editor demonstration. Records only Unity output, with disposable saves.
var game = UnityEngine.Object.FindFirstObjectByType<StickFighter.OfflineGameController>();
if (!UnityEditor.EditorApplication.isPlaying || game == null) throw new Exception("An owned offline Play session is required.");
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
object Read(object owner, string name) => owner.GetType().GetField(name, flags).GetValue(owner);
void Write(object owner, string name, object value) => owner.GetType().GetField(name, flags).SetValue(owner, value);
object Call(object owner, string name, params object[] values) => owner.GetType().GetMethod(name, flags).Invoke(owner, values);
var feedback = game.GetComponent<StickFighter.GameFeedback>();
var editor = game.GetComponent<StickFighter.MoveEditorController>();
var views = (System.Collections.Generic.Dictionary<string, GameObject>)Read(game, "views");
var keys = new[] { "StickFighter.Audio.Master", "StickFighter.Audio.Music", "StickFighter.Audio.Sfx", "StickFighter.Audio.Muted", "StickFighter.Comfort.Shake", "StickFighter.Comfort.ReducedMotion" };
var existed = keys.Select(PlayerPrefs.HasKey).ToArray();
var floats = keys.Take(3).Select(key => PlayerPrefs.GetFloat(key)).ToArray();
var integers = keys.Skip(3).Select(key => PlayerPrefs.GetInt(key)).ToArray();
var fields = new[] { "master", "music", "sfx", "muted", "shake", "reducedMotion", "focusLost", "applicationPaused" };
var previous = fields.Select(name => Read(feedback, name)).ToArray();
const int fps = 5;
int previousRate = Time.captureFramerate;
int sampleRate = AudioSettings.outputSampleRate;
int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : AudioSettings.speakerMode == AudioSpeakerMode.Stereo ? 2 : 0;
if (channels == 0) throw new Exception("Demo capture requires mono or stereo output; original audio configuration was preserved.");
string folder = System.IO.Path.GetFullPath("Temp/OfflineDemo-" + Guid.NewGuid().ToString("N"));
System.IO.Directory.CreateDirectory(folder);
var audio = new System.IO.BinaryWriter(System.IO.File.Open(System.IO.Path.Combine(folder, "game-audio.f32"), System.IO.FileMode.CreateNew));
if (!AudioRenderer.Start()) { audio.Dispose(); throw new Exception("Another Unity audio recording is already active."); }
Time.captureFramerate = fps;
Write(game, "store", new StickFighter.MoveStore(System.IO.Path.Combine(Application.temporaryCachePath, "OfflineDemo-" + Guid.NewGuid().ToString("N"))));
Call(game, "ReloadLibrary");
feedback.Master = .8f; feedback.Music = .55f; feedback.Sfx = .75f; feedback.Muted = false;
feedback.Shake = false; feedback.ReducedMotion = true;
game.Navigate("Home");
int frame = 0, lastFrame = -1, resultFrame = -1;
bool At(int referenceFrame) => frame == Mathf.RoundToInt(referenceFrame * fps / 15f);
bool saved = false, equipped = false, trainingHit = false, rematchReset = false;
string matchResult = "NotFinished";
double deadline = UnityEditor.EditorApplication.timeSinceStartup + 600;
UnityEditor.EditorApplication.CallbackFunction tick = null;
void Finish(string status, string error)
{
    UnityEditor.EditorApplication.update -= tick;
    AudioRenderer.Stop(); audio.Dispose(); Time.captureFramerate = previousRate;
    if (game != null) game.Navigate("Home");
    if (feedback != null)
    {
        for (int i = 0; i < fields.Length; i++) Write(feedback, fields[i], previous[i]);
        ((AudioSource)Read(feedback, "musicSource")).mute = feedback.Muted;
    }
    for (int i = 0; i < keys.Length; i++)
    {
        if (!existed[i]) PlayerPrefs.DeleteKey(keys[i]);
        else if (i < 3) PlayerPrefs.SetFloat(keys[i], floats[i]);
        else PlayerPrefs.SetInt(keys[i], integers[i - 3]);
    }
    PlayerPrefs.Save();
    System.IO.File.WriteAllText("output/m6-m10/demo-capture.txt", "status=" + status + "\nfolder=" + folder
        + "\nframes=" + frame + "\nfps=" + fps + "\nsampleRate=" + sampleRate + "\nchannels=" + channels
        + "\nsaved=" + saved + "\nequipped=" + equipped + "\ntrainingHit=" + trainingHit
        + "\nmatchResult=" + matchResult + "\nresultAtFrame=" + resultFrame
        + "\nrematchReset=" + rematchReset + "\nerror=" + error.Replace("\n", " "));
}
tick = () =>
{
    try
    {
        if (!UnityEditor.EditorApplication.isPlaying || game == null) throw new Exception("Demonstration session ended.");
        if (UnityEditor.EditorApplication.timeSinceStartup > deadline) throw new Exception("Capture exceeded ten minutes.");
        UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        if (lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;
        Write(feedback, "focusLost", false); Write(feedback, "applicationPaused", false);
        if ((bool)Read(game, "physicsFaulted")) throw new Exception("Physics fault during capture.");
        if ((bool)Read(game, "paused") && !(bool)Read(game, "ended")) Call(game, "Resume");
        feedback.SetPaused(false);
        if (At(30)) Call(game, "OpenDraft", StickFighter.MoveFactory.Kick());
        if (At(52))
        {
            Call(editor, "SelectFrame", 2, true); Call(editor, "SelectHandle", 9); Call(editor, "SetTool", 1);
            ((UnityEngine.UI.Slider)Read(editor, "angleSlider")).value = 91;
            Call(editor, "EndEdit");
        }
        if (At(75)) Call(game, "OpenSave");
        if (At(97))
        {
            views["SaveDialog"].GetComponentInChildren<TMPro.TMP_InputField>(true).text = "Demo Rocket";
            views["SaveDialog"].GetComponentsInChildren<UnityEngine.UI.Button>(true).First(button => button.name == "Button PREVIEW SAVE").onClick.Invoke();
            saved = (string)Read(game, "current") == "Library";
            if (!saved) throw new Exception("Demo move did not save.");
            var move = editor.Snapshot(); Call(game, "Equip", move, 0);
            equipped = ((StickFighter.MoveDefinition)Read(game, "slotA")).id == move.id;
        }
        if (At(120)) Call(game, "TestDraft");
        if (frame >= 8 * fps && frame < Mathf.RoundToInt(217 * fps / 15f))
        {
            var player = (StickFighter.PrototypeFighter)Read(game, "player");
            var target = (StickFighter.PrototypeFighter)Read(game, "opponent");
            player.PlayerInput = false;
            float distance = target.Position.x - player.Position.x;
            Write(game, "rightHeld", distance > .8f); Write(game, "leftHeld", distance < -.8f);
            if (Mathf.Abs(distance) < 1.1f) Call(game, "Attack", 0);
            trainingHit |= target.Health < StickFighter.FighterVitals.MaxHealth;
        }
        if (At(217)) game.Navigate("Back");
        if (At(240)) game.Navigate("Battle");
        if (frame >= 16 * fps && resultFrame < 0)
        {
            if ((bool)Read(game, "ended"))
            {
                resultFrame = frame; matchResult = (string)Read(game, "current");
            }
            else
            {
                var player = (StickFighter.PrototypeFighter)Read(game, "player");
                var target = (StickFighter.PrototypeFighter)Read(game, "opponent");
                player.PlayerInput = false;
                float distance = target.Position.x - player.Position.x;
                Write(game, "rightHeld", distance > .8f); Write(game, "leftHeld", distance < -.8f);
                if (Mathf.Abs(distance) < 1.1f) Call(game, "Attack", 0);
            }
        }
        if (resultFrame >= 0 && frame == resultFrame + 2 * fps)
        {
            Call(game, "StartMatch", false);
            rematchReset = ((StickFighter.PrototypeFighter)Read(game, "player")).Health == StickFighter.FighterVitals.MaxHealth
                && ((StickFighter.PrototypeFighter)Read(game, "opponent")).Health == StickFighter.FighterVitals.MaxHealth;
        }
        if (resultFrame >= 0 && frame == resultFrame + Mathf.RoundToInt(52 * fps / 15f)) game.Navigate("Home");
        if (resultFrame >= 0 && frame >= resultFrame + Mathf.RoundToInt(67 * fps / 15f))
        {
            if (!saved || !equipped || !trainingHit || !rematchReset) throw new Exception("Demonstration flow is incomplete.");
            Finish("Completed", ""); return;
        }
        if (frame > 60 * fps) throw new Exception("AI match did not finish within the demo budget.");
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "frame-" + frame.ToString("D6") + ".png"));
        int count = AudioRenderer.GetSampleCountForCaptureFrame() * channels;
        if (count > 0)
        {
            var buffer = new Unity.Collections.NativeArray<float>(count, Unity.Collections.Allocator.Temp);
            try
            {
                if (!AudioRenderer.Render(buffer)) throw new Exception("Unity audio capture failed.");
                float[] samples = buffer.ToArray();
                var bytes = new byte[samples.Length * sizeof(float)];
                System.Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length); audio.Write(bytes);
            }
            finally { buffer.Dispose(); }
        }
        frame++;
    }
    catch (Exception exception) { Finish("Failed", exception.Message); UnityEngine.Debug.LogException(exception); }
};
UnityEditor.EditorApplication.update += tick;
System.IO.File.WriteAllText("output/m6-m10/demo-capture.txt", "status=Recording\nfolder=" + folder);
return "Recording actual Editor gameplay and Unity audio; source saves/preferences are isolated and restored.";
