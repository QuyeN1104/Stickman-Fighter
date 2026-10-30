// Run with script eval_file only in an explicitly authorized, owned Play session.
var game = UnityEngine.Object.FindFirstObjectByType<StickFighter.OfflineGameController>();
if (!UnityEditor.EditorApplication.isPlaying || game == null) throw new Exception("An owned offline Play session is required.");
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
object Read(string name) => game.GetType().GetField(name, flags).GetValue(game);
void Write(string name, object value) => game.GetType().GetField(name, flags).SetValue(game, value);
void Call(string name, params object[] values) => game.GetType().GetMethod(name, flags).Invoke(game, values);
var report = "output/offline-validation/match-results.jsonl";
System.IO.File.WriteAllText(report, "");
int round = 0, lastFrame = -1;
float started = 0;
bool starting = true;
string phase = "Stand";
int strikes = 0;
float phaseStarted = -1, lastStrike = -10;
double deadline = UnityEditor.EditorApplication.timeSinceStartup + 600;
UnityEditor.EditorApplication.CallbackFunction tick = null;
tick = () =>
{
    try
    {
        if (!UnityEditor.EditorApplication.isPlaying || game == null) throw new Exception("Play session ended before match checks finished.");
        if (UnityEditor.EditorApplication.timeSinceStartup > deadline) throw new Exception("Match check exceeded ten minutes.");
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        if (phase == "Stand")
        {
            if (phaseStarted < 0) { game.Navigate("Training"); phaseStarted = Time.time; }
            if ((bool)Read("physicsFaulted")) throw new Exception("Standing caused a physics fault.");
            var standing = (StickFighter.PrototypeFighter)Read("player");
            if (float.IsNaN(standing.Position.y) || Mathf.Abs(standing.Position.y - 1.11f) > .3f)
                throw new Exception("Standing position became unstable.");
            if (Time.time - phaseStarted < 60) return;
            System.IO.File.AppendAllText(report, "{\"check\":\"60-second standing\",\"passed\":true}\n");
            phase = "Strikes";
        }
        if (phase == "Strikes")
        {
            if ((bool)Read("physicsFaulted")) throw new Exception("Attack/reset caused a physics fault.");
            if (Time.time - lastStrike < 1.1f) return;
            if (strikes == 20)
            {
                System.IO.File.AppendAllText(report, "{\"check\":\"10 punches, 10 kicks and 10 resets\",\"passed\":true}\n");
                phase = "Matches";
            }
            else
            {
                if (strikes % 2 == 0) Call("ResetMatch");
                var actor = (StickFighter.PrototypeFighter)Read("player");
                var move = strikes % 2 == 0 ? StickFighter.MoveFactory.Punch() : StickFighter.MoveFactory.Kick();
                if (!actor.Attack(move)) throw new Exception("Training rejected a ready attack.");
                strikes++;
                lastStrike = Time.time;
                return;
            }
        }
        if (starting)
        {
            game.Navigate("Battle");
            starting = false;
            started = Time.unscaledTime;
            return;
        }
        var player = (StickFighter.PrototypeFighter)Read("player");
        var opponent = (StickFighter.PrototypeFighter)Read("opponent");
        bool shouldWin = round % 2 == 0;
        if ((bool)Read("ended"))
        {
            string screen = (string)Read("current");
            bool won = screen == "Results";
            if (won != shouldWin) throw new Exception("Unexpected match outcome in round " + (round + 1) + ": " + screen);
            int playerHp = player.Health, opponentHp = opponent.Health;
            if (player.Attack(StickFighter.MoveFactory.Punch()) || opponent.Attack(StickFighter.MoveFactory.Kick()))
                throw new Exception("KO allowed a new attack.");
            if (player.Health != playerHp || opponent.Health != opponentHp) throw new Exception("KO changed health.");
            System.IO.File.AppendAllText(report, "{\"round\":" + (round + 1) + ",\"passed\":true,\"result\":\"" + screen
                + "\",\"playerHealth\":" + playerHp + ",\"opponentHealth\":" + opponentHp + "}\n");
            round++;
            if (round == 5)
            {
                game.Navigate("Home");
                UnityEditor.EditorApplication.update -= tick;
                return;
            }
            Call("StartMatch", false);
            started = Time.unscaledTime;
            return;
        }
        if ((bool)Read("paused")) throw new Exception("Match paused unexpectedly; inspect focus/physics fault.");
        if (Time.unscaledTime - started > 90) throw new Exception("Round " + (round + 1) + " did not finish within 90 simulated seconds; player=" + player.Health + ", opponent=" + opponent.Health);
        if (shouldWin)
        {
            float distance = opponent.Position.x - player.Position.x;
            Write("leftHeld", distance < -.8f);
            Write("rightHeld", distance > .8f);
            Call("Attack", 0);
        }
    }
    catch (Exception error)
    {
        UnityEditor.EditorApplication.update -= tick;
        if (game != null) game.Navigate("Home");
        System.IO.File.AppendAllText(report, "{\"passed\":false,\"error\":\"" + error.Message.Replace("\"", "'").Replace("\n", " ") + "\"}\n");
        UnityEngine.Debug.LogException(error);
    }
};
UnityEditor.EditorApplication.update += tick;
return "Five real AI matches started; results: " + report;
