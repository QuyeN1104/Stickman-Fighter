// Opt-in owned Play session: isolate touch commands from physical keyboard/gamepad input.
var game = UnityEngine.Object.FindFirstObjectByType<StickFighter.OfflineGameController>();
if (!UnityEditor.EditorApplication.isPlaying || game == null) throw new Exception("An owned offline Play session is required.");
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
game.Navigate("Training");
var player = (StickFighter.PrototypeFighter)game.GetType().GetField("player", flags).GetValue(game);
bool previousDeviceInput = player.PlayerInput;
player.PlayerInput = false;
var screens = (System.Collections.Generic.Dictionary<string, GameObject>)game.GetType().GetField("views", flags).GetValue(game);
var buttons = screens["Training"].GetComponentsInChildren<UnityEngine.UI.Button>();
var left = buttons.First(button => button.name == "Button LEFT").GetComponent<StickFighter.HeldControl>();
var right = buttons.First(button => button.name == "Button RIGHT").GetComponent<StickFighter.HeldControl>();
string path = "output/m6-m10/control-release.jsonl";
System.IO.File.WriteAllText(path, "");
int cycle = 0, lastFrame = -1;
bool held = false;
float began = Time.fixedTime;
double deadline = UnityEditor.EditorApplication.timeSinceStartup + 120;
UnityEditor.EditorApplication.CallbackFunction tick = null;
tick = () =>
{
    try
    {
        if (!UnityEditor.EditorApplication.isPlaying || player == null) throw new Exception("Verification session ended.");
        if (UnityEditor.EditorApplication.timeSinceStartup > deadline) throw new Exception("Control verification stalled.");
        if (lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;
        if (!held && cycle > 0 && began < 0)
        {
            var controller = player.GetComponent<StickmanController>();
            if ((float)controller.GetType().GetField("move", flags).GetValue(controller) == 0) began = Time.fixedTime;
            return;
        }
        var control = cycle % 2 == 0 ? right : left;
        var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { pointerId = 601 };
        if (!held && Time.fixedTime - began >= .3f)
        {
            if (cycle > 0)
            {
                float speed = player.GetComponent<Rigidbody2D>().linearVelocity.x;
                bool stopped = Mathf.Abs(speed) < .1f;
                var native = player.GetComponent<StickmanController>();
                float nativeMove = (float)native.GetType().GetField("move", flags).GetValue(native);
                var contacts = new ContactPoint2D[8];
                int contactCount = player.GetComponent<Rigidbody2D>().GetContacts(contacts);
                string contactNames = string.Join("/", contacts.Take(contactCount).Select(contact => contact.collider.name + ":" + contact.otherCollider.name));
                System.IO.File.AppendAllText(path, string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "{{\"cycle\":{0},\"passed\":{1},\"velocity\":{2},\"nativeMove\":{3},\"leftHeld\":{4},\"rightHeld\":{5},\"contacts\":\"{6}\",\"controllerEnabled\":{7},\"adapterEnabled\":{8},\"fixedElapsed\":{9}}}\n",
                    cycle, stopped ? "true" : "false", speed, nativeMove,
                    (bool)game.GetType().GetField("leftHeld", flags).GetValue(game) ? "true" : "false",
                    (bool)game.GetType().GetField("rightHeld", flags).GetValue(game) ? "true" : "false", contactNames,
                    native.enabled ? "true" : "false", player.ControlsEnabled ? "true" : "false", Time.fixedTime - began));
                if (!stopped) throw new Exception("Touch release failed without physical-device input.");
            }
            if (cycle == 20)
            {
                UnityEditor.EditorApplication.update -= tick;
                player.PlayerInput = previousDeviceInput;
                game.Navigate("Home");
                return;
            }
            control.OnPointerDown(pointer); held = true; began = Time.fixedTime;
        }
        else if (held && Time.fixedTime - began >= .15f)
        {
            control.OnPointerUp(pointer); held = false; began = -1; cycle++;
        }
    }
    catch (Exception exception)
    {
        UnityEditor.EditorApplication.update -= tick;
        left.Release(); right.Release();
        if (player != null) player.PlayerInput = previousDeviceInput;
        if (game != null) game.Navigate("Home");
        System.IO.File.AppendAllText(path, "{\"passed\":false,\"error\":\"" + exception.Message.Replace("\"", "'") + "\"}\n");
        UnityEngine.Debug.LogException(exception);
    }
};
UnityEditor.EditorApplication.update += tick;
return "Twenty alternating touch press/release cycles started; native controller code is unchanged.";
