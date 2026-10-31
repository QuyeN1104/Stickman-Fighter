using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed class OfflineGameController : MonoBehaviour
    {
        [SerializeField] private GameObject[] screens;
        [SerializeField] private Transform arena;
        [SerializeField] private Camera arenaCamera;
        [SerializeField] private Sprite bodySprite;
        [SerializeField] private Sprite headSprite;
        [SerializeField] private GameObject prototypePrefab;
        [SerializeField] private TextMeshProUGUI notice;
        private readonly Stack<string> history = new Stack<string>();
        private readonly Dictionary<string, GameObject> views = new Dictionary<string, GameObject>();
        private readonly List<MoveDefinition> library = new List<MoveDefinition>();
        private MoveStore store;
        private MoveEditorController editor;
        private MoveLibraryController libraryView;
        private GameFeedback feedback;
        private PrototypeFighter player, opponent;
        private MoveDefinition slotA, slotB, testMove, pendingDraft;
        private string equippedA, equippedB, current = "Home", background = "Home", beforeSettings = "Home", settingsBackground = "Home";
        private bool matchActive, training, paused, ended, leftHeld, rightHeld, jumpHeld, physicsFaulted;
        private float aiDelay, matchTime, noticeUntil;
        private RenderTexture arenaTexture;
        private RectTransform arenaViewport;
        private Vector2 playerHealthSize, enemyHealthSize, dummyHealthSize;
        private RectTransform playerHealthFill, enemyHealthFill, dummyHealthFill;
        private TextMeshProUGUI clockLabel;
        private int displayedSecond = -1;

        public void Configure(GameObject[] screenObjects, Transform world, Camera camera, Sprite shape, Sprite headShape, GameObject prototype, TextMeshProUGUI noticeLabel)
        {
            screens = screenObjects;
            arena = world;
            arenaCamera = camera;
            bodySprite = shape;
            headSprite = headShape;
            prototypePrefab = prototype;
            notice = noticeLabel;
        }

        private void Start()
        {
            Time.timeScale = 1;
            if (Application.isMobilePlatform)
            {
                Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
            foreach (var screen in screens) views.Add(screen.name, screen);
            feedback = gameObject.AddComponent<GameFeedback>();
            feedback.Initialize(arenaCamera);
            store = new MoveStore(Path.Combine(Application.persistentDataPath, "moves-v1"));
            ReloadLibrary();
            foreach (var screen in screens)
            {
                foreach (var label in screen.GetComponentsInChildren<TextMeshProUGUI>(true)) label.richText = false;
                foreach (var button in screen.GetComponentsInChildren<Button>(true))
                {
                    button.onClick = new Button.ButtonClickedEvent();
                    var route = button.GetComponent<OfflineRoute>();
                    var reviewLink = button.GetComponent<UIReview.UiReviewLink>();
                    string destination = route != null ? route.Destination : reviewLink != null ? reviewLink.Destination : null;
                    if (destination != null)
                    {
                        string target = destination;
                        button.onClick.AddListener(() => Navigate(target));
                    }
                }
            }
            editor = gameObject.AddComponent<MoveEditorController>();
            editor.Initialize(views["SimpleEditor"].transform);
            editor.Open(slotA);
            editor.TestRequested += TestDraft;
            editor.SaveRequested += OpenSave;
            editor.BackRequested += LeaveEditor;
            editor.Feedback += cue => feedback.Cue(cue);
            libraryView = gameObject.AddComponent<MoveLibraryController>();
            libraryView.Initialize(views["Library"].transform);
            libraryView.EditRequested += NewDraft;
            libraryView.EquipRequested += Equip;
            libraryView.Feedback += cue => feedback.Cue(cue);
            BindTemplates();
            BindDialogs();
            BindSettings();
            SetupArenaView("Training");
            SetupArenaView("Battle");
            foreach (string id in new[] { "Training", "Battle" }) BindCombat(id);
            playerHealthSize = AlignHealth("Battle", "PlayerHealthFill", "PlayerHealthTrack");
            enemyHealthSize = AlignHealth("Battle", "OpponentHealthFill", "OpponentHealthTrack");
            dummyHealthSize = AlignHealth("Training", "DummyHealthFill", "DummyHealthTrack");
            playerHealthFill = Find(views["Battle"].transform, "PlayerHealthFill").GetComponent<RectTransform>();
            enemyHealthFill = Find(views["Battle"].transform, "OpponentHealthFill").GetComponent<RectTransform>();
            dummyHealthFill = Find(views["Training"].transform, "DummyHealthFill").GetComponent<RectTransform>();
            clockLabel = Find(views["Battle"].transform, "Text 00:48").GetComponent<TextMeshProUGUI>();
            Relabel();
            var noticePanel = (RectTransform)notice.transform.parent;
            noticePanel.anchorMin = noticePanel.anchorMax = new Vector2(.5f, 0);
            noticePanel.pivot = new Vector2(.5f, 0);
            noticePanel.anchoredPosition = Vector2.zero;
            noticePanel.sizeDelta = new Vector2(900, 56);
            notice.rectTransform.anchorMin = Vector2.zero; notice.rectTransform.anchorMax = Vector2.one;
            notice.rectTransform.offsetMin = new Vector2(12, 2); notice.rectTransform.offsetMax = new Vector2(-12, -2);
            notice.enableAutoSizing = true; notice.fontSizeMin = 18; notice.fontSizeMax = 22;
            Show("Home");
        }

        private void ReloadLibrary()
        {
            slotA = MoveFactory.Punch();
            slotB = MoveFactory.Kick();
            library.Clear();
            library.AddRange(store.LoadAll(out var warning));
            if (warning != null) Notify(warning, true);
            var loadout = store.LoadLoadout(out warning);
            equippedA = loadout[0]; equippedB = loadout[1];
            if (equippedA != null && store.TryLoad(equippedA, out var a, out var errorA)) slotA = a;
            if (equippedB != null && store.TryLoad(equippedB, out var b, out var errorB)) slotB = b;
            if (warning != null) Notify(warning, true);
        }

        private void BindTemplates()
        {
            BindAt("Templates", "STRAIGHT PUNCH/Content/Button MAKE IT MINE  >", () => NewDraft(MoveFactory.Punch()));
            BindAt("Templates", "FRONT KICK/Content/Button MAKE IT MINE  >", () => NewDraft(MoveFactory.Kick()));
        }

        private void NewDraft(MoveDefinition move)
        {
            if (editor.IsDirty)
            {
                pendingDraft = move;
                Show("UnsavedDialog");
                return;
            }
            OpenDraft(move);
        }

        private void OpenDraft(MoveDefinition move)
        {
            try
            {
                editor.Open(move);
                testMove = null;
                Navigate("SimpleEditor");
            }
            catch (ArgumentException exception) { Notify(exception.Message, true); }
            catch (InvalidOperationException exception) { Notify(exception.Message, true); }
        }

        private void BindDialogs()
        {
            Bind("SaveDialog", "Button PREVIEW SAVE", SaveDraft);
            Bind("SaveDialog", "Button Preview error state", () => { });
            Find(views["SaveDialog"].transform, "Button Preview error state").gameObject.SetActive(false);
            Bind("UnsavedDialog", "Button LEAVE PREVIEW", () =>
            {
                if (pendingDraft != null)
                {
                    var next = pendingDraft;
                    pendingDraft = null;
                    OpenDraft(next);
                }
                else { editor.Open(slotA); Show("Templates"); }
            });
            Bind("UnsavedDialog", "Button KEEP EDITING", () => { pendingDraft = null; Show("SimpleEditor"); });
            Bind("Pause", "Button RESUME PREVIEW", Resume);
            Bind("SaveError", "Button BACK", () => Show("SimpleEditor"));
            Bind("SaveError", "Button RETRY PREVIEW", OpenSave);
            Bind("Unavailable", "Button BACK TO MODES", () => Show(background));
            foreach (string id in new[] { "Results", "Defeat" })
                Bind(id, "Button REMATCH PREVIEW", () => StartMatch(false));
        }

        private void BindSettings()
        {
            var root = views["Settings"].transform;
            Slider master = Find(root, "Slider Master volume").GetComponent<Slider>();
            Slider music = Find(root, "Slider Music").GetComponent<Slider>();
            Slider sfx = Find(root, "Slider Sound effects").GetComponent<Slider>();
            master.value = feedback.Master; music.value = feedback.Music; sfx.value = feedback.Sfx;
            master.onValueChanged.AddListener(value => feedback.Master = value);
            music.onValueChanged.AddListener(value => feedback.Music = value);
            sfx.onValueChanged.AddListener(value => feedback.Sfx = value);
            var mute = Find(root, "Toggle Mute all audio").GetComponent<Toggle>();
            var shake = Find(root, "Toggle Camera shake").GetComponent<Toggle>();
            var reduced = Find(root, "Toggle Reduced motion").GetComponent<Toggle>();
            mute.isOn = feedback.Muted; shake.isOn = feedback.Shake; reduced.isOn = feedback.ReducedMotion;
            mute.onValueChanged.AddListener(value => feedback.Muted = value);
            shake.onValueChanged.AddListener(value => feedback.Shake = value);
            reduced.onValueChanged.AddListener(value => feedback.ReducedMotion = value);
        }

        private void SetupArenaView(string id)
        {
            var root = views[id].transform;
            foreach (Transform child in root)
                if (child.name.StartsWith("Stickman ", StringComparison.Ordinal)) child.gameObject.SetActive(false);
            if (arenaTexture == null)
            {
                arenaCamera.clearFlags = CameraClearFlags.SolidColor;
                arenaCamera.backgroundColor = Color.clear;
                arenaTexture = new RenderTexture(1600, 432, 16, RenderTextureFormat.ARGB32) { name = "Offline Arena" };
                arenaCamera.targetTexture = arenaTexture;
            }
            var imageObject = new GameObject("Physical Arena", typeof(RectTransform), typeof(RawImage));
            var rect = imageObject.GetComponent<RectTransform>();
            rect.SetParent(root, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(0, -210);
            rect.sizeDelta = new Vector2(1600, 432);
            arenaViewport = rect;
            var image = imageObject.GetComponent<RawImage>();
            image.texture = arenaTexture;
            image.raycastTarget = false;
            var firstHud = id == "Training" ? Find(root, "Text YOU") : Find(root, "Text Quick jab  +  Front kick");
            rect.SetSiblingIndex(firstHud.GetSiblingIndex());
        }

        private void BindCombat(string id)
        {
            var root = views[id].transform;
            var left = Find(root, "Button LEFT").gameObject.AddComponent<HeldControl>();
            var right = Find(root, "Button RIGHT").gameObject.AddComponent<HeldControl>();
            left.Changed += value => leftHeld = value;
            right.Changed += value => rightHeld = value;
            var jump = Find(root, "Button JUMP").gameObject.AddComponent<HeldControl>();
            jump.Changed += value =>
            {
                jumpHeld = value;
                if (value && CanPlay) player.Jump();
            };
            Bind(id, "Button JUMP", () => { });
            Bind(id, "Button A  /  JAB", () => Attack(0));
            Bind(id, "Button B  /  KICK", () => Attack(1));
            if (id == "Training") Bind(id, "Button RESET", ResetMatch);
            else Find(root, "Button PREVIEW RESULT").gameObject.SetActive(false);
        }

        private bool CanPlay => matchActive && !paused && !ended && player != null;

        public void Navigate(string destination)
        {
            feedback.Cue(destination == "Back" ? "back" : "select");
            if (destination == "AdvancedEditor") destination = "Unavailable";
            if (destination == "ResetPreview") { ResetMatch(); return; }
            if (destination == "Training") { testMove = null; StartMatch(true); return; }
            if (destination == "Battle") { StartMatch(false); return; }
            if (destination == "Pause") { Pause(); return; }
            if (destination == "Settings")
            {
                beforeSettings = current;
                settingsBackground = background;
                if (matchActive) Pause();
                Show("Settings"); return;
            }
            if (destination == "Back")
            {
                if (current == "Settings")
                {
                    background = settingsBackground;
                    Show(matchActive && paused && !ended ? "Pause" : beforeSettings);
                    return;
                }
                if (current == "Pause") { Resume(); return; }
                if (current == "SimpleEditor") { LeaveEditor(); return; }
                if (current == "SaveDialog" || current == "SaveError" || current == "UnsavedDialog")
                {
                    pendingDraft = null;
                    Show("SimpleEditor"); return;
                }
                if (matchActive)
                {
                    string next = training ? testMove != null ? "SimpleEditor" : "Home" : "FightModes";
                    StopMatch(); Show(next); return;
                }
                Show(history.Count > 0 ? history.Pop() : "Home"); return;
            }
            if (destination == "Home" || destination == "FightModes" || destination == "Templates" || destination == "Library" || destination == "SimpleEditor")
                StopMatch();
            if (destination == "Library") RefreshLibrary();
            if (!views.ContainsKey(destination)) return;
            if (destination == "Home") history.Clear();
            else if (destination != current && !IsOverlay(current)) history.Push(current);
            Show(destination);
        }

        private void Show(string id)
        {
            if (!views.ContainsKey(id)) return;
            bool overlay = IsOverlay(id);
            if (!overlay) background = id;
            current = id;
            foreach (var pair in views) pair.Value.SetActive(pair.Key == id || overlay && pair.Key == background);
            views[id].transform.SetAsLastSibling();
            notice.transform.parent.SetAsLastSibling();
        }

        private static bool IsOverlay(string id) => id == "Pause" || id == "Results" || id == "Defeat"
            || id == "SaveDialog" || id == "SaveError" || id == "UnsavedDialog" || id == "Unavailable" || id == "Ready";

        private void OpenSave()
        {
            views["SaveDialog"].GetComponentInChildren<TMP_InputField>(true).text = editor.Snapshot().name;
            Show("SaveDialog");
        }

        private void SaveDraft()
        {
            var move = editor.Snapshot();
            move.name = views["SaveDialog"].GetComponentInChildren<TMP_InputField>(true).text.Trim();
            var existing = library.Find(item => item.id == move.id);
            if (existing != null && existing.name != move.name) move.id = Guid.NewGuid().ToString("N");
            if (!store.Save(move, out var error))
            {
                Show("SaveError"); Notify(error, true); return;
            }
            editor.Open(move);
            ReloadLibrary();
            feedback.Cue("save");
            RefreshLibrary();
            Show("Library");
            Notify("Saved " + move.name);
        }

        private void LeaveEditor()
        {
            pendingDraft = null;
            if (editor.IsDirty) Show("UnsavedDialog");
            else Navigate("Templates");
        }

        private void TestDraft()
        {
            testMove = editor.Snapshot();
            StartMatch(true);
        }

        private void Equip(MoveDefinition move, int slot)
        {
            string a = slot == 0 ? move.id : equippedA, b = slot == 1 ? move.id : equippedB;
            if (!store.SaveLoadout(a, b, out var error)) { Notify(error, true); return; }
            equippedA = a; equippedB = b;
            if (slot == 0) slotA = MoveFactory.Clone(move); else slotB = MoveFactory.Clone(move);
            feedback.Cue("equip"); RefreshLibrary(); Notify("Equipped " + move.name + " in " + (slot == 0 ? "A" : "B"));
        }

        private void RefreshLibrary()
        {
            libraryView.Refresh(library, slotA.name, slotB.name);
        }

        private void StartMatch(bool practice)
        {
            StopMatch();
            if (!practice) testMove = null;
            training = practice;
            arena.gameObject.SetActive(true);
            player = CreateFighter("Player", new Vector2(-1.2f, 1.15f), 1, new Color(.024f, .114f, .286f));
            opponent = CreateFighter("Opponent", new Vector2(1.2f, 1.15f), -1, new Color(1f, .42f, .34f));
            player.Target = opponent;
            player.PlayerInput = true;
            opponent.Target = player;
            opponent.IsTrainingDummy = practice;
            player.KnockedOut += OnKnockout;
            opponent.KnockedOut += OnKnockout;
            matchActive = true; paused = ended = false;
            matchTime = aiDelay = 0;
            displayedSecond = -1;
            Time.timeScale = 1;
            feedback.SetContext(true); feedback.SetPaused(false); feedback.Cue("ready");
            Show(practice ? "Training" : "Battle");
            RefreshHealth();
            RefreshCombatLabels();
            Notify(practice ? "Training — A uses " + (testMove ?? slotA).name : "Fight!");
        }

        private PrototypeFighter CreateFighter(string label, Vector2 position, int facing, Color color)
        {
            var instance = Instantiate(prototypePrefab, arena, false);
            instance.name = label;
            var fighter = instance.GetComponent<PrototypeFighter>();
            fighter.Configure(position, facing, color);
            fighter.Feedback += (cue, point) => feedback.Cue(cue, point);
            fighter.Damaged += victim => feedback.Flash(victim.gameObject);
            fighter.Faulted += (victim, reason) =>
            {
                physicsFaulted = true;
                Pause();
                Find(views["Pause"].transform, "Button RESUME PREVIEW").GetComponentInChildren<TextMeshProUGUI>().text = "RESET ROUND";
                Notify(reason + " Reset the round to continue.", true);
            };
            return fighter;
        }

        private void OnKnockout(PrototypeFighter victim)
        {
            player.ControlsEnabled = opponent.ControlsEnabled = false;
            ReleaseControls();
            RefreshHealth();
            if (training)
            {
                Notify("Dummy KO — reset to keep training.");
                ended = true;
                return;
            }
            ended = true;
            paused = true;
            ReleaseControls();
            bool won = victim == opponent;
            feedback.Cue(won ? "victory" : "defeat");
            Show(won ? "Results" : "Defeat");
            Time.timeScale = 0;
        }

        private void Attack(int slot)
        {
            if (!CanPlay) return;
            player.Face(opponent.Position.x);
            player.Attack(slot == 0 ? testMove ?? slotA : slotB);
        }

        private void Update()
        {
            if (notice != null && Time.unscaledTime > noticeUntil) notice.transform.parent.gameObject.SetActive(false);
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (CanPlay) Pause(); else Navigate("Back");
            }
            if (!CanPlay) return;
            var keyboard = Keyboard.current;
            float axis = (rightHeld ? 1 : 0) - (leftHeld ? 1 : 0);
            bool heldJump = jumpHeld;
            if (keyboard != null)
            {
                if (keyboard.jKey.wasPressedThisFrame) Attack(0);
                if (keyboard.kKey.wasPressedThisFrame) Attack(1);
            }
            player.SetJumpHeld(heldJump);
            player.Move(axis);
            matchTime += Time.deltaTime;
            if (!training) RunComputer();
            RefreshHealth();
            if (displayedSecond != (int)matchTime)
            {
                displayedSecond = (int)matchTime;
                clockLabel.text = (displayedSecond / 60).ToString("00") + ":" + (displayedSecond % 60).ToString("00");
            }
        }

        private void LateUpdate()
        {
            if (arenaTexture == null || arenaViewport == null) return;
            Vector2 size = arenaViewport.rect.size;
            float scale = Mathf.Min(1, 2048f / Mathf.Max(size.x, size.y));
            int width = Mathf.Max(1, Mathf.RoundToInt(size.x * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(size.y * scale));
            if (arenaTexture.width == width && arenaTexture.height == height) return;
            arenaTexture.Release();
            arenaTexture.width = width; arenaTexture.height = height;
            arenaTexture.Create();
            arenaCamera.aspect = width / (float)height;
        }

        private void RunComputer()
        {
            if (!opponent.Alive) return;
            float distance = player.Position.x - opponent.Position.x;
            opponent.Face(player.Position.x);
            opponent.Move(Mathf.Abs(distance) > 1.1f ? Mathf.Sign(distance) : 0);
            aiDelay -= Time.deltaTime;
            if (Mathf.Abs(distance) < 1.5f && aiDelay <= 0f)
            {
                opponent.Attack(UnityEngine.Random.value < .6f ? computerPunch : computerKick);
                aiDelay = UnityEngine.Random.Range(.8f, 1.3f);
            }
        }

        private readonly MoveDefinition computerPunch = MoveFactory.Punch(), computerKick = MoveFactory.Kick();

        private void ResetMatch()
        {
            if (!matchActive) return;
            player.ResetFighter(); opponent.ResetFighter();
            player.ControlsEnabled = opponent.ControlsEnabled = true;
            physicsFaulted = false;
            Find(views["Pause"].transform, "Button RESUME PREVIEW").GetComponentInChildren<TextMeshProUGUI>().text = "RESUME";
            ended = paused = false; matchTime = aiDelay = 0;
            displayedSecond = -1;
            ReleaseControls(); feedback.ClearEffects(); feedback.SetPaused(false);
            Time.timeScale = 1;
            Show(training ? "Training" : "Battle");
            RefreshHealth();
        }

        private void Pause()
        {
            if (!matchActive || ended) return;
            paused = true;
            ReleaseControls(); player.CancelInput(); opponent.CancelInput();
            feedback.SetPaused(true);
            Time.timeScale = 0;
            Show("Pause");
        }

        private void Resume()
        {
            if (!matchActive || ended) { Navigate("Home"); return; }
            if (physicsFaulted) { ResetMatch(); return; }
            paused = false;
            Time.timeScale = 1;
            feedback.SetPaused(false);
            Show(training ? "Training" : "Battle");
        }

        private void StopMatch()
        {
            ReleaseControls();
            matchActive = paused = ended = physicsFaulted = false;
            Time.timeScale = 1;
            if (player != null) { player.CancelInput(); player.gameObject.SetActive(false); Destroy(player.gameObject); }
            if (opponent != null) { opponent.CancelInput(); opponent.gameObject.SetActive(false); Destroy(opponent.gameObject); }
            player = opponent = null;
            arena.gameObject.SetActive(false);
            if (feedback != null) { feedback.ClearEffects(); feedback.SetPaused(false); feedback.SetContext(false); }
        }

        private void ReleaseControls()
        {
            leftHeld = rightHeld = jumpHeld = false;
            foreach (var screen in screens)
                foreach (var control in screen.GetComponentsInChildren<HeldControl>(true)) control.Release();
        }

        private void OnApplicationFocus(bool focused) { if (!focused && matchActive) Pause(); }
        private void OnApplicationPause(bool suspended) { if (suspended && matchActive) Pause(); }

        private void OnDestroy()
        {
            Time.timeScale = 1;
            if (arenaTexture != null) { arenaTexture.Release(); Destroy(arenaTexture); }
        }

        private static void Health(RectTransform fill, Vector2 size, int health)
        {
            fill.sizeDelta = new Vector2(size.x * health / 100f, size.y);
        }

        private Vector2 AlignHealth(string id, string fillName, string trackName)
        {
            var fill = Find(views[id].transform, fillName).GetComponent<RectTransform>();
            var track = Find(views[id].transform, trackName).GetComponent<RectTransform>();
            fill.anchoredPosition = track.anchoredPosition;
            fill.sizeDelta = track.sizeDelta;
            return track.sizeDelta;
        }

        private void RefreshHealth()
        {
            if (player == null || opponent == null) return;
            Health(playerHealthFill, playerHealthSize, player.Health);
            Health(enemyHealthFill, enemyHealthSize, opponent.Health);
            Health(dummyHealthFill, dummyHealthSize, opponent.Health);
        }

        private void RefreshCombatLabels()
        {
            foreach (string id in new[] { "Training", "Battle" })
            {
                foreach (int slot in new[] { 0, 1 })
                {
                    string name = slot == 0 ? "Button A  /  JAB" : "Button B  /  KICK";
                    var text = Find(views[id].transform, name).GetComponentInChildren<TextMeshProUGUI>();
                    string moveName = slot == 0 ? (training ? testMove ?? slotA : slotA).name : slotB.name;
                    text.text = (slot == 0 ? "A / " : "B / ") + moveName;
                    text.enableAutoSizing = true; text.fontSizeMin = 17; text.fontSizeMax = 26;
                }
            }
            Find(views["Training"].transform, "Text Quick jab  /  your training loadout").GetComponent<TextMeshProUGUI>().text
                = testMove != null ? "Testing draft / " + testMove.name : "Equipped moves / " + slotA.name + " + " + slotB.name;
            Find(views["Battle"].transform, "Text Quick jab  +  Front kick").GetComponent<TextMeshProUGUI>().text = slotA.name + " + " + slotB.name;
        }

        private void Notify(string message, bool error = false)
        {
            if (notice == null) return;
            notice.text = message;
            notice.transform.parent.gameObject.SetActive(true);
            notice.transform.parent.SetAsLastSibling();
            noticeUntil = Time.unscaledTime + (error ? 9f : 3f);
            if (error && feedback != null) feedback.Cue("error");
        }

        private void Bind(string id, string name, UnityEngine.Events.UnityAction action)
        {
            var button = Find(views[id].transform, name).GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent(); button.onClick.AddListener(action);
        }
        private void BindAt(string id, string path, UnityEngine.Events.UnityAction action)
        {
            var button = views[id].transform.Find(path).GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent(); button.onClick.AddListener(action);
        }
        internal static Transform Find(Transform root, string name)
        {
            foreach (Transform child in root)
            {
                if (child.name == name) return child;
                var result = Find(child, name);
                if (result != null) return result;
            }
            return null;
        }

        private void Relabel()
        {
            var replacements = new Dictionary<string, string>
            {
                { "UI PREVIEW", "OFFLINE" },
                { "Try the match-screen preview", "Challenge a computer opponent" },
                { "PREVIEW MATCH", "VS COMPUTER" }, { "START PREVIEW", "START FIGHT" },
                { "RESUME PREVIEW", "RESUME" }, { "REMATCH PREVIEW", "REMATCH" },
                { "MOCK ROUND", "ELAPSED" }, { "UI PREVIEW · NO MATCH LOGIC", "VS COMPUTER" },
                { "Stationary preview · controls show pressed states only", "Move · Jump · Try your equipped moves" },
                { "Static match layout · timer, health and fighters are sample data", "Touch controls · Keyboard A/D, Space, J/K" },
                { "Example matchup · no countdown or battle is running", "Use your equipped A/B moves" },
                { "UI preview · no simulation is running", "Paused — resume when you are ready" },
                { "Sample result · no match has been played", "Edit your move or spar again" },
                { "EXAMPLE RESULT", "MATCH COMPLETE" }, { "PREVIEW SAVE", "SAVE MOVE" },
                { "LEAVE PREVIEW", "DISCARD CHANGES" }, { "RETRY PREVIEW", "TRY AGAIN" },
                { "Name field and save are a visual preview.\nNo move data will be written.", "Stored locally on this device.\nA previous version is kept as backup." },
                { "This is a sample unsaved-changes state.\nNo real draft will be saved or discarded.", "Your draft has unsaved changes.\nLeave and discard these changes?" },
                { "UI only · no audio is playing\nValues are not saved.", "Preferences save automatically.\nReduced motion limits accents and shake." },
                { "Sliders and toggles preview visual states only.", "Music, effects and comfort preferences are stored locally." },
                { "PREVIEW SETTINGS", "DEVICE SETTINGS" },
                { "PREVIEW ERROR", "SAVE ERROR" }, { "SAMPLE ERROR STATE", "DRAFT PRESERVED" },
                { "An example of a recoverable error.", "Your draft is still available." },
                { "Example: storage is unavailable.\nKeep editing or return to the save dialog.\nNo save was attempted in this preview.", "Your move could not be saved.\nSee the error message above.\nRename to save a new copy if needed." },
                { "Local 1v1 and Online are future modes.\nThis review shows their place in the UI;\nno battle or connection will start.", "Advanced editing, Local 1v1 and Online\nare planned for a later version.\nTraining and Vs Computer are available." },
                { "BACK TO MODES", "BACK" },
                { "Two ways to create", "Start with a template" },
                { "Simple starts with a template. Advanced starts with you.", "Simple editing is available. Advanced editing is planned for later." }
            };
            foreach (var screen in screens)
                foreach (var label in screen.GetComponentsInChildren<TextMeshProUGUI>(true))
                    if (replacements.TryGetValue(label.text, out var value)) label.text = value;
            Find(views["Battle"].transform, "Button Preview defeat").gameObject.SetActive(false);
        }
    }
}
