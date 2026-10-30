// Explicitly authorized, owned Editor session only. This is not a device benchmark.
var game = UnityEngine.Object.FindFirstObjectByType<StickFighter.OfflineGameController>();
if (!UnityEditor.EditorApplication.isPlaying || game == null || Time.captureFramerate != 0)
    throw new Exception("Start an owned Play session without a capture already running.");
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
object Read(string name) => game.GetType().GetField(name, flags).GetValue(game);
void Write(string name, object value) => game.GetType().GetField(name, flags).SetValue(game, value);
object Call(string name, params object[] values) => game.GetType().GetMethod(name, flags).Invoke(game, values);
var directory = System.IO.Path.Combine(Application.temporaryCachePath, "OfflineSoak-" + Guid.NewGuid().ToString("N"));
var store = new StickFighter.MoveStore(directory);
var punch = StickFighter.MoveFactory.Punch(); punch.name = "Soak Punch";
var kick = StickFighter.MoveFactory.Kick(); kick.name = "Soak Kick";
if (!store.Save(punch, out var error) || !store.Save(kick, out error) || !store.SaveLoadout(punch.id, kick.id, out error))
    throw new Exception(error);
Write("store", store); Call("ReloadLibrary");
var editor = game.GetComponent<StickFighter.MoveEditorController>();
var csv = new System.IO.StreamWriter("output/m6-m10/soak-frames.csv", false);
csv.WriteLine("elapsed_seconds,frame_interval_ms,managed_bytes,screen,active_gameplay");
string[] modes = { "SimpleEditor", "Training", "Battle", "Pause", "Home", "Library", "Settings", "Home" };
double started = UnityEditor.EditorApplication.timeSinceStartup;
double lastTime = started, lastAudit = started, resultSince = -1;
int lastFrame = -1, currentMode = -1, rows = 0, audits = 0;
UnityEditor.EditorApplication.CallbackFunction tick = null;
void Finish(string status, string reason)
{
    UnityEditor.EditorApplication.update -= tick;
    csv.Dispose();
    if (game != null) game.Navigate("Home");
    System.IO.File.WriteAllText("output/m6-m10/soak-status.txt", "status=" + status
        + "\nelapsedSeconds=" + (UnityEditor.EditorApplication.timeSinceStartup - started).ToString(System.Globalization.CultureInfo.InvariantCulture)
        + "\nframes=" + rows + "\naudits=" + audits + "\nsaveDirectory=" + directory + "\nerror=" + reason.Replace("\n", " "));
}
tick = () =>
{
    try
    {
        if (!UnityEditor.EditorApplication.isPlaying || game == null) throw new Exception("Soak session ended early.");
        double now = UnityEditor.EditorApplication.timeSinceStartup;
        double elapsed = now - started;
        if (elapsed >= 600)
        {
            var restarted = new StickFighter.MoveStore(directory);
            var ids = restarted.LoadLoadout(out var warning);
            if (warning != null || ids[0] != punch.id || ids[1] != kick.id
                || !restarted.TryLoad(punch.id, out _, out error) || !restarted.TryLoad(kick.id, out _, out error))
                throw new Exception("Reload after mixed session failed: " + warning + " " + error);
            Finish("Completed", ""); return;
        }
        if (now - lastTime > 20) throw new Exception("Editor stopped advancing frames for twenty seconds.");
        if (lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;
        int mode = (int)(elapsed / 8) % modes.Length;
        if (mode != currentMode)
        {
            game.Navigate("Home");
            if (modes[mode] == "SimpleEditor") editor.Open(punch);
            if (modes[mode] == "Pause") game.Navigate("Training");
            game.Navigate(modes[mode]);
            currentMode = mode; resultSince = -1;
            if (modes[mode] == "Library")
            {
                punch.tracks[0].keys[1].angle = -7;
                if (!store.Save(punch, out error)) throw new Exception(error);
                Call("ReloadLibrary");
            }
        }
        string screen = (string)Read("current");
        bool active = (bool)Read("matchActive") && !(bool)Read("paused") && !(bool)Read("ended");
        if (active)
        {
            var player = (StickFighter.PrototypeFighter)Read("player");
            var target = (StickFighter.PrototypeFighter)Read("opponent");
            player.PlayerInput = false;
            float distance = target.Position.x - player.Position.x;
            Write("rightHeld", distance > .8f); Write("leftHeld", distance < -.8f);
            Call("Attack", 0);
        }
        else if ((bool)Read("ended") && (modes[mode] == "Training" || modes[mode] == "Battle"))
        {
            if (resultSince < 0) resultSince = now;
            if (now - resultSince > 1) { Call("ResetMatch"); resultSince = -1; }
        }
        if (now - lastAudit >= 1)
        {
            if ((bool)Read("physicsFaulted")) throw new Exception("Physics fault during normal mixed session.");
            if (UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length != 1
                || UnityEngine.Object.FindObjectsByType<StickFighter.PrototypeFighter>(FindObjectsSortMode.None).Length > 2)
                throw new Exception("UI or actor ownership grew during navigation.");
            var feedback = game.GetComponent<StickFighter.GameFeedback>();
            if (feedback.GetComponentsInChildren<AudioSource>().Length != 9 || feedback.GetComponentsInChildren<LineRenderer>().Length != 8)
                throw new Exception("Feedback pools grew during navigation.");
            audits++; lastAudit = now; csv.Flush();
            System.IO.File.WriteAllText("output/m6-m10/soak-status.txt", "status=Running\nelapsedSeconds="
                + elapsed.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\nframes=" + rows + "\naudits=" + audits);
        }
        csv.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F4},{1:F4},{2},{3},{4}",
            elapsed, (now - lastTime) * 1000, System.GC.GetTotalMemory(false), screen, active ? 1 : 0));
        lastTime = now; rows++;
    }
    catch (Exception exception) { Finish("Failed", exception.Message); UnityEngine.Debug.LogException(exception); }
};
UnityEditor.EditorApplication.update += tick;
return "Ten-minute Editor mixed-session soak started with disposable saves; frame measurements are not Android performance evidence.";
