// Opt-in owned Play session: real whiff/contact events and focus/pause/reset cleanup.
var game = UnityEngine.Object.FindFirstObjectByType<StickFighter.OfflineGameController>();
if (!UnityEditor.EditorApplication.isPlaying || game == null) throw new Exception("An owned offline Play session is required.");
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
object Read(object owner, string name) => owner.GetType().GetField(name, flags).GetValue(owner);
void Call(object owner, string name, params object[] values) => owner.GetType().GetMethod(name, flags).Invoke(owner, values);
void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
string output = "output/m6-m10/feedback-lifecycle.jsonl";
System.IO.File.WriteAllText(output, "");
void Passed(string check) => System.IO.File.AppendAllText(output, "{\"check\":\"" + check + "\",\"passed\":true}\n");
game.Navigate("Training");
var player = (StickFighter.PrototypeFighter)Read(game, "player");
var target = (StickFighter.PrototypeFighter)Read(game, "opponent");
var feedback = game.GetComponent<StickFighter.GameFeedback>();
bool oldDeviceInput = player.PlayerInput;
player.PlayerInput = false;
var cues = new System.Collections.Generic.List<string>();
System.Action<string, Vector2> collect = (cue, position) => cues.Add(cue);
player.Feedback += collect;
int phase = 0, frame = -1;
float began = Time.unscaledTime;
double deadline = UnityEditor.EditorApplication.timeSinceStartup + 120;
UnityEditor.EditorApplication.CallbackFunction tick = null;
tick = () =>
{
    try
    {
        if (!UnityEditor.EditorApplication.isPlaying || player == null) throw new Exception("Session ended.");
        if (UnityEditor.EditorApplication.timeSinceStartup > deadline) throw new Exception("Feedback verification stalled.");
        if (frame == Time.frameCount) return;
        frame = Time.frameCount;
        if (phase == 0 && Time.unscaledTime - began > .5f)
        {
            cues.Clear(); Require(player.Attack(StickFighter.MoveFactory.Punch()), "Ready punch was rejected");
            phase++; began = Time.unscaledTime;
        }
        else if (phase == 1 && Time.unscaledTime - began > 1.1f)
        {
            Require(target.Health == StickFighter.FighterVitals.MaxHealth && cues.Count(cue => cue == "swing") == 1
                && !cues.Contains("hit") && !cues.Contains("dummy"), "Whiff generated contact feedback");
            Passed("Whiff has one swing and no contact damage/effect event");
            phase++;
        }
        else if (phase == 2)
        {
            game.GetType().GetField("rightHeld", flags).SetValue(game, target.Position.x - player.Position.x > .8f);
            if (target.Position.x - player.Position.x > 1f) return;
            game.GetType().GetField("rightHeld", flags).SetValue(game, false);
            cues.Clear();
            var move = StickFighter.MoveFactory.Kick();
            move.tracks[(int)StickFighter.JointId.RightHip].keys[2].angle = 91;
            Require(player.Attack(move), "Ready authored kick was rejected");
            phase++; began = Time.unscaledTime;
        }
        else if (phase == 3 && Time.unscaledTime - began > 1.1f)
        {
            Require(target.Health == StickFighter.FighterVitals.MaxHealth - 18 && cues.Count(cue => cue == "stronghit") == 1,
                "Authored strike did not produce exactly one resolved contact");
            Passed("Authored contact deals damage once and emits one impact cue");
            game.Navigate("Pause");
            Require(Time.timeScale == 0, "Pause did not stop gameplay");
            var voices = (AudioSource[])Read(feedback, "voices");
            Require(voices.All(voice => !voice.isPlaying), "Pause left gameplay voices running");
            phase++; began = Time.unscaledTime;
        }
        else if (phase == 4 && Time.unscaledTime - began > .3f)
        {
            Require(target.Health == StickFighter.FighterVitals.MaxHealth - 18, "Paused contact continued damaging target");
            Passed("Pause stops gameplay audio and contact damage");
            Call(game, "ResetMatch");
            Require(player.Health == StickFighter.FighterVitals.MaxHealth && target.Health == StickFighter.FighterVitals.MaxHealth && Time.timeScale == 1,
                "Reset did not restore health/time");
            Require(feedback.GetComponentsInChildren<LineRenderer>().All(line => !line.enabled), "Reset left an impact effect");
            Passed("Reset restores health and clears transient effects");
            Call(game, "OnApplicationFocus", false); Call(feedback, "OnApplicationFocus", false);
            Require((bool)Read(game, "paused") && Time.timeScale == 0, "Focus loss did not pause");
            Call(game, "OnApplicationFocus", true); Call(feedback, "OnApplicationFocus", true);
            Require((bool)Read(game, "paused"), "Focus return resumed without user action");
            game.Navigate("Back");
            Require(Time.timeScale == 1 && !(bool)Read(game, "leftHeld") && !(bool)Read(game, "rightHeld"), "Resume restored held movement");
            Passed("Focus return requires deliberate resume without held input");
            UnityEditor.EditorApplication.update -= tick;
            player.Feedback -= collect; player.PlayerInput = oldDeviceInput;
            game.Navigate("Home");
        }
    }
    catch (Exception exception)
    {
        UnityEditor.EditorApplication.update -= tick;
        if (player != null) { player.Feedback -= collect; player.PlayerInput = oldDeviceInput; }
        if (game != null) { Call(feedback, "OnApplicationFocus", true); game.Navigate("Home"); }
        System.IO.File.AppendAllText(output, "{\"passed\":false,\"error\":\"" + exception.Message.Replace("\"", "'") + "\"}\n");
        UnityEngine.Debug.LogException(exception);
    }
};
UnityEditor.EditorApplication.update += tick;
return "Real feedback lifecycle verification started.";
