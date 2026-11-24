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
        private readonly MoveDefinition[] gestureMoves = new MoveDefinition[SkillLoadout.Count];
        private readonly List<CombatControls> combatControls = new List<CombatControls>();
        private string[] bindingIds;
        private readonly MoveDefinition[] guardLoadouts = new MoveDefinition[SkillLoadout.GuardCount];
        private string[] guardIds;
        private MoveSavePanel savePanel;
        private MoveManagementPanel managementPanel;
        private string[] managementSkills, managementGuards;
        private MoveDefinition editorSavedVersion;
        private CombatTimeEffects timeEffects;
        private CombatExchange exchange;
        private bool knockoutPending, touchGuardHeld, keyboardGuardHeld;
        private SkillGesture heldGuardDirection;
        private SkillBindingsPanel bindingPanel;
        private FighterProportions proportions;
        private string current = "Home", background = "Home", beforeSettings = "Home", settingsBackground = "Home";
        private bool matchActive, training, paused, ended, leftHeld, rightHeld, jumpHeld, physicsFaulted;
        private float aiDelay, matchTime, noticeUntil;
        private RenderTexture arenaTexture;
        private RectTransform arenaViewport;
        private Camera uiDisplayCamera;
        private MatchHistoryDatabase matchHistory;
        private CurrencyWallet wallet;
        private AchievementManager achievementManager;
        private ShopManager shopManager;
        private AchievementsViewController achievementsController;
        private ShopViewController shopController;
        private CustomizeGearController customizeGearController;
        private int matchMaxCombo, matchCurrentCombo, matchGuardBlocks, matchDamageDealt;
        private float lastPlayerHitTime;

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
            EnsureDisplayCamera();
            timeEffects = gameObject.AddComponent<CombatTimeEffects>();
            exchange = gameObject.AddComponent<CombatExchange>();
            exchange.ContactResolved += point => timeEffects.Hit();
            exchange.HitResolved += OnCombatHitResolved;
            timeEffects.ResetRound();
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
            proportions = prototypePrefab.GetComponent<StickmanController>().Proportions.Copy();
            proportions.Validate();
            editor.SetProportions(proportions);
            var guardProfile = prototypePrefab.GetComponent<PrototypeFighter>().GuardProfileSettings;
            editor.SetGuardSettings(guardProfile);
            editor.Initialize(views["SimpleEditor"].transform);
            LoadEditorMove(slotA);
            editor.TestRequested += TestDraft;
            editor.SaveRequested += OpenSave;
            editor.BackRequested += LeaveEditor;
            editor.Feedback += cue => feedback.Cue(cue);
            libraryView = gameObject.AddComponent<MoveLibraryController>();
            libraryView.SetProportions(proportions);
            libraryView.SetGuardSettings(guardProfile);
            libraryView.Initialize(views["Library"].transform);
            libraryView.EditRequested += NewDraft;
            libraryView.AssignRequested += move => OpenMoveAction(MoveManagementAction.Assign, move);
            libraryView.CopyRequested += move => OpenMoveAction(MoveManagementAction.Copy, move);
            libraryView.DeleteRequested += move => OpenMoveAction(MoveManagementAction.Delete, move);
            libraryView.Feedback += cue => feedback.Cue(cue);
            BindTemplates();
            BindDialogs();
            BindSettings();
            SetupArenaView("Training");
            SetupArenaView("Battle");
            foreach (string id in new[] { "Training", "Battle" }) BindCombat(id);
            var bindingTemplate = Find(views["Battle"].transform, "Button A  /  JAB").GetComponentInChildren<TextMeshProUGUI>();
            bindingPanel = gameObject.AddComponent<SkillBindingsPanel>();
            var modalRoot = views["Battle"].transform.parent;
            bindingPanel.Initialize(modalRoot, bindingTemplate.font,
                Find(views["Battle"].transform, "Button A  /  JAB").GetComponent<Image>().sprite,
                index => gestureMoves[index].name, direction => guardLoadouts[direction].name, SaveBinding);
            savePanel = gameObject.AddComponent<MoveSavePanel>();
            savePanel.Initialize(modalRoot, views["SaveDialog"].GetComponentInChildren<TMP_InputField>(true),
                Find(views["Battle"].transform, "Button A  /  JAB").GetComponent<Image>().sprite, SaveDraft);
            managementPanel = gameObject.AddComponent<MoveManagementPanel>();
            managementPanel.Initialize(modalRoot, views["SaveDialog"].GetComponentInChildren<TMP_InputField>(true),
                Find(views["Battle"].transform, "Button A  /  JAB").GetComponent<Image>().sprite, ApplyMoveAction);
            var loadoutPanel = views["Library"].transform.Find("TrainingLoadout");
            foreach (string oldSlot in new[] { "SlotA", "SlotB", "Text A  ·  Quick jab", "Text B  ·  Front kick" })
                loadoutPanel.Find(oldSlot).gameObject.SetActive(false);
            var bindingButton = GameplayUi.Button(loadoutPanel, "Button GESTURE BINDINGS",
                "SET A-C / D GUARD", 264, 20, 724, 70, bindingTemplate.font, GameplayUi.Yellow);
            bindingButton.onClick.AddListener(OpenBindings);
            Relabel();
            var noticePanel = (RectTransform)notice.transform.parent;
            noticePanel.anchorMin = noticePanel.anchorMax = new Vector2(.5f, 1f);
            noticePanel.pivot = new Vector2(.5f, 1f);
            noticePanel.anchoredPosition = new Vector2(0f, -18f);
            noticePanel.sizeDelta = new Vector2(680f, 52f);
            var noticeBg = noticePanel.GetComponent<Image>();
            if (noticeBg != null) { noticeBg.color = new Color(0.024f, 0.114f, 0.286f, 0.94f); noticeBg.raycastTarget = false; }
            notice.raycastTarget = false;
            notice.rectTransform.anchorMin = Vector2.zero; notice.rectTransform.anchorMax = Vector2.one;
            notice.rectTransform.offsetMin = new Vector2(20, 4); notice.rectTransform.offsetMax = new Vector2(-20, -4);
            notice.enableAutoSizing = true; notice.fontSizeMin = 16; notice.fontSizeMax = 21;
            wallet = new CurrencyWallet(Path.Combine(Application.persistentDataPath, "economy-v1.json"));
            wallet.CoinsChanged += _ => RefreshHomeWallet();
            matchHistory = new MatchHistoryDatabase(Path.Combine(Application.persistentDataPath, "match-history-v1.json"));
            achievementManager = new AchievementManager(Path.Combine(Application.persistentDataPath, "achievements-v1.json"));
            shopManager = new ShopManager(Path.Combine(Application.persistentDataPath, "inventory-v1.json"));
            shopManager.ItemEquipped += _ => RefreshCustomizeGear();
            if (views.ContainsKey("Achievements"))
            {
                achievementsController = gameObject.AddComponent<AchievementsViewController>();
                achievementsController.Initialize(views["Achievements"].transform, achievementManager, matchHistory, wallet, cue => feedback.Cue(cue));
            }
            if (views.ContainsKey("Shop"))
            {
                shopController = gameObject.AddComponent<ShopViewController>();
                shopController.Initialize(views["Shop"].transform, shopManager, wallet, cue => feedback.Cue(cue));
                shopController.MovePackPurchased += OnShopMovePackPurchased;
            }
            if (views.ContainsKey("Library"))
            {
                var shopSprites = views.ContainsKey("Shop") ? views["Shop"].GetComponent<ShopSpriteLibrary>() : null;
                customizeGearController = gameObject.AddComponent<CustomizeGearController>();
                customizeGearController.Initialize(views["Library"].transform, shopManager, shopSprites,
                    cue => feedback.Cue(cue), Navigate, RefreshCustomizeGear);
            }
            RefreshHomeWallet();
            RefreshCustomizeGear();
            Show("Home");
        }

        private void RefreshHomeWallet()
        {
            if (wallet == null || !views.ContainsKey("Home")) return;
            var wTxt = Find(views["Home"].transform, "WalletText")?.GetComponent<TextMeshProUGUI>();
            if (wTxt != null) wTxt.text = $"{wallet.Coins:N0}";
        }

        private void RefreshCustomizeGear()
        {
            if (shopManager == null || !views.ContainsKey("Library")) return;
            var gearPill = Find(views["Library"].transform, "EquippedGearPill");
            if (gearPill == null) return;
            var spriteLib = views.ContainsKey("Shop") ? views["Shop"].GetComponent<ShopSpriteLibrary>() : null;
            var skinImg = gearPill.Find("EquippedSkinIcon")?.GetComponent<Image>();
            if (skinImg != null && spriteLib != null)
            {
                var sp = spriteLib.GetSprite(shopManager.EquippedSkinId);
                if (sp != null) skinImg.sprite = sp;
            }
            var accObj = gearPill.Find("EquippedAccIcon")?.gameObject;
            if (accObj != null && spriteLib != null)
            {
                bool hasAcc = !string.IsNullOrEmpty(shopManager.EquippedAccessoryId);
                accObj.SetActive(hasAcc);
                if (hasAcc) accObj.GetComponent<Image>().sprite = spriteLib.GetSprite(shopManager.EquippedAccessoryId);
            }
            var gearTxt = gearPill.Find("EquippedGearText")?.GetComponent<TextMeshProUGUI>();
            if (gearTxt != null)
            {
                string label = shopManager.EquippedSkinId.Replace("skin_", "").ToUpperInvariant();
                if (!string.IsNullOrEmpty(shopManager.EquippedAccessoryId))
                    label += " + " + shopManager.EquippedAccessoryId.Replace("acc_", "").ToUpperInvariant();
                gearTxt.text = label;
            }
        }

        private void OnShopMovePackPurchased(string packId)
        {
            if (store == null) return;
            MoveKind kind = packId == "move_tornado" ? MoveKind.Kick : packId == "move_ironwall" ? MoveKind.Guard : MoveKind.Punch;
            var move = MoveFactory.CreateDefault(kind);
            move.name = packId == "move_uppercut" ? "Dragon Uppercut"
                : packId == "move_tornado" ? "Tornado Kick"
                : "Iron Wall Guard";
            if (store.Create(move, out _))
            {
                ReloadLibrary();
                achievementManager?.OnMoveSaved(library.Count);
                Notify($"Unlocked {move.name} in CUSTOMIZE!");
            }
        }

        private void ReloadLibrary()
        {
            library.Clear(); library.AddRange(store.LoadAll(out var warning));
            if (warning != null) Notify(warning, true);
            bindingIds = store.LoadGestureBindings(out warning, out guardIds);
            if (warning != null) Notify(warning, true);
            for (int i = 0; i < gestureMoves.Length; i++)
            {
                if (store.TryResolveBinding(bindingIds[i], out var move, out _)) gestureMoves[i] = move;
                else { bindingIds[i] = SkillLoadout.DefaultId(i); gestureMoves[i] = SkillLoadout.Builtin(bindingIds[i]); }
            }
            for (int i = 0; i < guardLoadouts.Length; i++)
            {
                if (store.TryResolveBinding(guardIds[i], out var guard, out _) && guard.kind == MoveKind.Guard) guardLoadouts[i] = guard;
                else { guardIds[i] = SkillLoadout.DefaultGuardId(i); guardLoadouts[i] = SkillLoadout.Builtin(guardIds[i]); }
            }
            slotA = gestureMoves[0]; slotB = gestureMoves[5];
            foreach (var controls in combatControls) controls.Refresh();
        }

        private void BindTemplates()
        {
            var screen = views["Templates"];
            var source = Find(views["Battle"].transform, "Button A  /  JAB").GetComponent<Button>();
            var creation = screen.AddComponent<MoveCreationView>();
            creation.Initialize(screen.transform, source.GetComponentInChildren<TextMeshProUGUI>(true).font,
                source.GetComponent<Image>().sprite, proportions,
                kind => NewDraft(MoveFactory.CreateDefault(kind)), () => Navigate("Back"));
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
                LoadEditorMove(move);
                testMove = null;
                Navigate("SimpleEditor");
            }
            catch (ArgumentException exception) { Notify(exception.Message, true); }
            catch (InvalidOperationException exception) { Notify(exception.Message, true); }
        }

        private void LoadEditorMove(MoveDefinition move)
        {
            editor.Open(move);
            editorSavedVersion = store.TryLoad(move.id, out _, out _) ? MoveFactory.Clone(move) : null;
        }

        private void BindDialogs()
        {
            BindAny("SaveDialog", SaveDraft, "Button SAVE", "Button PREVIEW SAVE");
            var previewErr = Find(views["SaveDialog"].transform, "Button Preview error state");
            if (previewErr != null) previewErr.gameObject.SetActive(false);
            BindAny("UnsavedDialog", () =>
            {
                if (pendingDraft != null)
                {
                    var next = pendingDraft;
                    pendingDraft = null;
                    OpenDraft(next);
                }
                else { LoadEditorMove(slotA); Show("Templates"); }
            }, "Button DISCARD", "Button LEAVE PREVIEW");
            BindAny("UnsavedDialog", () => { pendingDraft = null; Show("SimpleEditor"); }, "Button KEEP EDITING");
            BindAny("Pause", Resume, "Button RESUME", "Button RESUME PREVIEW");
            BindAny("SaveError", () => Show("SimpleEditor"), "Button BACK");
            BindAny("SaveError", OpenSave, "Button RETRY", "Button RETRY PREVIEW");
            BindAny("Unavailable", () => Show(background), "Button BACK", "Button BACK TO MODES");
            foreach (string id in new[] { "Results", "Defeat" })
                BindAny(id, () => StartMatch(false), "Button REMATCH", "Button REMATCH PREVIEW");
        }

        private void BindAny(string id, UnityEngine.Events.UnityAction action, params string[] names)
        {
            if (!views.ContainsKey(id)) return;
            foreach (var name in names)
            {
                var found = Find(views[id].transform, name);
                if (found != null)
                {
                    var button = found.GetComponent<Button>();
                    if (button != null)
                    {
                        button.onClick = new Button.ButtonClickedEvent();
                        button.onClick.AddListener(action);
                    }
                    return;
                }
            }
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

        private void EnsureDisplayCamera()
        {
            if (uiDisplayCamera != null) return;
            var canvas = GetComponent<Canvas>();
            int displayIndex = canvas != null ? canvas.targetDisplay : 0;
            foreach (var existing in Camera.allCameras)
            {
                if (existing == arenaCamera || existing.gameObject.scene != gameObject.scene
                    || existing.targetTexture != null || existing.targetDisplay != displayIndex
                    || arena != null && existing.transform.IsChildOf(arena)) continue;
                uiDisplayCamera = existing;
                return;
            }
            var display = new GameObject("UI Display Camera");
            display.transform.SetParent(transform, false);
            uiDisplayCamera = display.AddComponent<Camera>();
            // The arena renders to a texture and is disabled in menus. Keep the UI display alive separately.
            uiDisplayCamera.clearFlags = CameraClearFlags.SolidColor;
            uiDisplayCamera.backgroundColor = GameplayUi.Mist;
            uiDisplayCamera.cullingMask = 0;
            uiDisplayCamera.depth = -1000f;
            uiDisplayCamera.orthographic = true;
            uiDisplayCamera.allowHDR = false;
            uiDisplayCamera.allowMSAA = false;
            uiDisplayCamera.targetDisplay = displayIndex;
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
            var controls = root.gameObject.AddComponent<CombatControls>();
            controls.Initialize(root, Attack, OnTouchGuard,
                OpenBindings, (button, gesture) => button == 0 && gesture == SkillGesture.Tap && testMove != null
                    ? testMove.name : gestureMoves[SkillLoadout.Index(button, gesture)].name,
                gesture => guardLoadouts[(int)gesture].name);
            combatControls.Add(controls);
            if (id == "Training") Bind(id, "Button RESET", ResetMatch);
            else
            {
                var previewRes = Find(root, "Button PREVIEW RESULT");
                if (previewRes != null) previewRes.gameObject.SetActive(false);
            }
        }

        private bool CanPlay => matchActive && !paused && !ended && !knockoutPending && player != null;

        private void OnTouchGuard(bool held, SkillGesture direction)
        {
            touchGuardHeld = held; heldGuardDirection = direction;
            ApplyGuardInput();
        }
        private void ApplyGuardInput()
        {
            if (player == null) return;
            bool held = CanPlay && (touchGuardHeld || keyboardGuardHeld);
            player.SetGuardHeld(held, held ? guardLoadouts[(int)(touchGuardHeld ? heldGuardDirection : SkillGesture.Tap)] : null);
        }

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
                if (current == "Home") return;
                if (current == "Settings")
                {
                    background = settingsBackground;
                    Show(matchActive && paused && !ended ? "Pause" : beforeSettings);
                    return;
                }
                if (current == "Pause") { Resume(); return; }
                if (current == "Unavailable" || current == "Ready") { Show(background); return; }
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
            if (destination == "Home" || destination == "FightModes" || destination == "Templates" || destination == "Library" || destination == "SimpleEditor" || destination == "Shop" || destination == "Achievements")
                StopMatch();
            if (destination == "Home") RefreshHomeWallet();
            if (destination == "Library") { RefreshLibrary(); RefreshCustomizeGear(); customizeGearController?.Refresh(); }
            if (destination == "Achievements") achievementsController?.Refresh();
            if (destination == "Shop") shopController?.Refresh();
            if (!views.ContainsKey(destination)) return;
            if (destination == "Home") history.Clear();
            else if (destination != current && !IsOverlay(current) && !IsOverlay(destination)) history.Push(current);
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
            if (!TrySnapshot(out var move)) return;
            Show("SimpleEditor");
            savePanel.Open(move, editorSavedVersion != null);
        }

        private bool TrySnapshot(out MoveDefinition move)
        {
            try { move = editor.Snapshot(); return true; }
            catch (InvalidOperationException exception) { Notify(exception.Message, true); }
            catch (ArgumentException exception) { Notify(exception.Message, true); }
            move = null; return false;
        }

        private void SaveDraft()
        {
            if (!TrySnapshot(out var move)) return;
            move.name = savePanel.IsOpen ? savePanel.MoveName : views["SaveDialog"].GetComponentInChildren<TMP_InputField>(true).text.Trim();
            var selection = savePanel.IsOpen ? savePanel.Selection : new bool[SkillLoadout.TotalCount];
            if (!SkillLoadout.ApplySelection(move.id, move.kind, selection, bindingIds, guardIds, out var nextSkills, out var nextGuards))
            { savePanel.Error("Choose Guard moves only for guard directions."); return; }
            if (move.kind != MoveKind.Guard && Array.Exists(nextGuards, id => id == move.id))
            { savePanel.Error("This move is assigned to D. Reassign those guard slots before changing its type."); return; }
            string error;
            bool saved = editorSavedVersion == null ? store.Create(move, out error) : store.Update(editorSavedVersion, move, out error);
            if (!saved)
            {
                if (savePanel.IsOpen) savePanel.Error(error);
                else { Show("SaveError"); Notify(error, true); }
                return;
            }
            editor.Open(move);
            editorSavedVersion = MoveFactory.Clone(move);
            bool hasSelection = Array.Exists(selection, value => value);
            bool assigned = !hasSelection || store.SaveGestureBindings(nextSkills, nextGuards, out error);
            ReloadLibrary(); RefreshLibrary(move.id); RefreshCombatLabels();
            achievementManager?.OnMoveSaved(library.Count);
            if (!assigned) { savePanel.Error("Move saved; controls unchanged. " + error); return; }
            savePanel.Close(); feedback.Cue("save");
            Show("Library");
            Notify("Saved " + move.name + (hasSelection ? " and selected combinations." : "."));
        }

        private void LeaveEditor()
        {
            pendingDraft = null;
            if (editor.IsDirty) Show("UnsavedDialog");
            else Navigate("Templates");
        }

        private void TestDraft()
        {
            if (!TrySnapshot(out testMove)) return;
            StartMatch(true);
        }

        private void OpenMoveAction(MoveManagementAction action, MoveDefinition move)
        {
            ReloadLibrary(); RefreshLibrary(move.id);
            if (!store.TryLoad(move.id, out var current, out var error)
                || JsonUtility.ToJson(current) != JsonUtility.ToJson(move))
            { Notify(error ?? "This move changed. Select it again.", true); return; }
            managementSkills = (string[])bindingIds.Clone();
            managementGuards = (string[])guardIds.Clone();
            managementPanel.Open(action, current, library, managementSkills, managementGuards);
        }

        private bool ApplyMoveAction(MoveManagementAction action, MoveDefinition move, string name, bool[] selection)
        {
            string error; string focus = move.id; bool success;
            if (action == MoveManagementAction.Assign)
                success = store.Assign(move, selection, managementSkills, managementGuards, out error);
            else if (action == MoveManagementAction.Copy)
            {
                success = store.Copy(move, name, out var copy, out error);
                if (success) focus = copy.id;
            }
            else if (action == MoveManagementAction.Delete)
            {
                success = store.Delete(move, out error, managementSkills, managementGuards);
                focus = null;
                if (success && testMove != null && testMove.id == move.id) testMove = null;
            }
            else { managementPanel.Error("Unknown move action."); return false; }
            if (!success) { managementPanel.Error(error); return false; }
            ReloadLibrary(); RefreshLibrary(focus); RefreshCombatLabels();
            if (player != null) player.SetGuardHeld(false);
            feedback.Cue(action == MoveManagementAction.Assign ? "equip" : "save");
            Notify(error ?? (action == MoveManagementAction.Assign ? "Assignments updated."
                : action == MoveManagementAction.Copy ? "Independent copy created; controls unchanged."
                : "Move deleted; its controls returned to their defaults."));
            return true;
        }

        private void OpenBindings()
        {
            if (matchActive && !ended) Pause();
            bindingPanel.Open(library);
        }

        private bool SaveBinding(int index, string id)
        {
            var next = (string[])bindingIds.Clone();
            var guards = (string[])guardIds.Clone();
            if (index >= SkillLoadout.Count && index < SkillLoadout.TotalCount) guards[index - SkillLoadout.Count] = id;
            else if (index >= 0 && index < SkillLoadout.Count) next[index] = id;
            else return false;
            if (!store.SaveGestureBindings(next, guards, out var error)) { Notify(error, true); return false; }
            ReloadLibrary(); RefreshLibrary();
            if (player != null) player.SetGuardHeld(false);
            RefreshCombatLabels();
            return true;
        }

        private void RefreshLibrary(string focusId = null)
        {
            libraryView.Refresh(library, bindingIds, guardIds, focusId);
        }

        private void StartMatch(bool practice)
        {
            StopMatch();
            if (!practice) testMove = null;
            training = practice;
            arena.gameObject.SetActive(true);
            player = CreateFighter("Player", new Vector2(-1.2f, 1.15f), 1, shopManager != null ? shopManager.GetEquippedSkinColor() : new Color(.024f, .114f, .286f));
            if (shopManager != null && !string.IsNullOrEmpty(shopManager.EquippedAccessoryId) && views.ContainsKey("Shop"))
            {
                var accSprite = views["Shop"].GetComponent<ShopSpriteLibrary>()?.GetSprite(shopManager.EquippedAccessoryId);
                if (accSprite != null) player.EquipAccessory(shopManager.EquippedAccessoryId, accSprite);
            }
            opponent = CreateFighter("Opponent", new Vector2(1.2f, 1.15f), -1, new Color(1f, .42f, .34f));
            player.Exchange = opponent.Exchange = exchange;
            exchange.Clear();
            player.Target = opponent;
            player.PlayerInput = true;
            opponent.Target = player;
            opponent.IsTrainingDummy = practice;
            player.KnockedOut += OnKnockout;
            opponent.KnockedOut += OnKnockout;
            matchActive = true; paused = ended = knockoutPending = false;
            matchTime = aiDelay = 0;
            matchMaxCombo = matchCurrentCombo = matchGuardBlocks = matchDamageDealt = 0;
            lastPlayerHitTime = -10f;
            timeEffects.ResetRound();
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
            fighter.Damaged += victim =>
            {
                feedback.Flash(victim.gameObject);
                RefreshHealth();
            };
            fighter.PhysicalImpact += point => { if (CanPlay) { timeEffects.Hit(); feedback.Cue("hit", point); } };
            fighter.Faulted += (victim, reason) =>
            {
                physicsFaulted = true;
                Pause();
                var resumeBtn = Find(views["Pause"].transform, "Button RESUME") ?? Find(views["Pause"].transform, "Button RESUME PREVIEW");
                if (resumeBtn != null) resumeBtn.GetComponentInChildren<TextMeshProUGUI>().text = "RESET ROUND";
                Notify(reason + " Reset the round to continue.", true);
            };
            return fighter;
        }

        private void OnCombatHitResolved(CombatHit hit)
        {
            if (!matchActive || training) return;
            if (hit.Attacker == player)
            {
                if (!hit.Protected)
                {
                    matchDamageDealt += hit.Damage;
                    if (Time.time - lastPlayerHitTime <= 1.8f) matchCurrentCombo++;
                    else matchCurrentCombo = 1;
                    lastPlayerHitTime = Time.time;
                    if (matchCurrentCombo > matchMaxCombo) matchMaxCombo = matchCurrentCombo;
                }
            }
            else if (hit.Victim == player)
            {
                if (hit.Protected) matchGuardBlocks++;
                else matchCurrentCombo = 0;
            }
        }

        private void OnKnockout(PrototypeFighter victim)
        {
            RefreshHealth();
            if (knockoutPending) return;
            knockoutPending = true;
            ReleaseControls();
            player.SetCinematic(true); opponent.SetCinematic(true);
            timeEffects.BeginKnockout();
        }

        private void FinishKnockout()
        {
            ended = paused = true;
            timeEffects.SetPaused(true);
            feedback.SetPaused(true);
            RefreshHealth();
            if (training) { Notify("KO — reset the round to train again."); return; }
            var outcome = RoundResults.Evaluate(player.Health, opponent.Health);
            bool draw = outcome == RoundOutcome.Draw;
            bool won = outcome == RoundOutcome.PlayerWon;
            Find(views["Results"].transform, "Text VICTORY!").GetComponent<TextMeshProUGUI>().text = draw ? "DOUBLE KO / DRAW" : "VICTORY!";
            Find(views["Results"].transform, "Text YOU  1  :  0  COMPUTER").GetComponent<TextMeshProUGUI>().text
                = draw ? "BOTH FIGHTERS KNOCKED OUT" : "YOU  1  :  0  COMPUTER";
            feedback.Cue(draw ? "ko" : won ? "victory" : "defeat");
            int coinsEarned = won ? 100 : draw ? 50 : 20;
            wallet?.AddCoins(coinsEarned);

            int playerHpPct = Mathf.RoundToInt(player.Health * 100f);
            int opponentHpPct = Mathf.RoundToInt(opponent.Health * 100f);
            string outcomeStr = won ? "VICTORY" : draw ? "DOUBLE KO" : "DEFEAT";

            int currentStreak = 0;
            if (matchHistory != null)
            {
                matchHistory.GetStats(out _, out _, out currentStreak, out _);
            }
            if (won) currentStreak++; else if (!draw) currentStreak = 0;

            var record = new MatchRecord(null, "VS COMPUTER", "Bot", outcomeStr,
                matchTime, playerHpPct, opponentHpPct, matchMaxCombo, matchDamageDealt, matchGuardBlocks, coinsEarned);
            matchHistory?.RecordMatch(record);

            achievementManager?.OnMatchFinished(won, player.Health >= 1f, matchMaxCombo, matchGuardBlocks, currentStreak);
            string targetScreen = draw || won ? "Results" : "Defeat";
            var rewardText = Find(views[targetScreen].transform, "RewardText")?.GetComponent<TextMeshProUGUI>();
            if (rewardText != null) rewardText.text = $"+{coinsEarned}";
            Show(targetScreen);
        }

        private void Attack(int slot, SkillGesture gesture)
        {
            if (!CanPlay || slot < 0 || slot >= SkillLoadout.AttackButtons) return;
            player.Move((rightHeld ? 1 : 0) - (leftHeld ? 1 : 0));
            int index = SkillLoadout.Index(slot, gesture);
            bool testingMove = index == 0 && testMove != null;
            var move = testingMove ? testMove : gestureMoves[index];
            bool accepted = testingMove || !SkillLoadout.IsBuiltin(bindingIds[index])
                ? player.AttackAuthored(move) : player.Attack(move);
            if (!accepted && move.kind == MoveKind.Guard) Notify("Not enough stamina or fighter is recovering.");
        }

        private void Update()
        {
            if (notice != null && Time.unscaledTime > noticeUntil) notice.transform.parent.gameObject.SetActive(false);
            if (managementPanel != null && managementPanel.IsOpen)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) managementPanel.Close();
                return;
            }
            if (savePanel != null && savePanel.IsOpen)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) savePanel.Close();
                return;
            }
            if (bindingPanel != null && bindingPanel.IsOpen)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) bindingPanel.Close();
                return;
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (matchActive && !paused && !ended) Pause(); else Navigate("Back");
            }
            if (knockoutPending && matchActive && !ended)
            {
                RefreshHealth();
                if (!paused && timeEffects.RoundFinished && !player.IsPlayingAuthoredAttack
                    && !opponent.IsPlayingAuthoredAttack) FinishKnockout();
                return;
            }
            if (!CanPlay) return;
            var keyboard = Keyboard.current;
            float axis = (rightHeld ? 1 : 0) - (leftHeld ? 1 : 0);
            bool heldJump = jumpHeld;
            if (keyboard != null)
            {
                if (keyboard.jKey.wasPressedThisFrame) Attack(0, SkillGesture.Tap);
                if (keyboard.kKey.wasPressedThisFrame) Attack(1, SkillGesture.Tap);
                if (keyboard.lKey.wasPressedThisFrame) Attack(2, SkillGesture.Tap);
                bool heldGuard = keyboard.leftShiftKey.isPressed || keyboard.iKey.isPressed;
                if (heldGuard != keyboardGuardHeld) { keyboardGuardHeld = heldGuard; ApplyGuardInput(); }
            }
            player.SetJumpHeld(heldJump);
            player.Move(axis);
            matchTime += Time.deltaTime;
            if (!training) RunComputer();
            RefreshHealth();
        }

        private void LateUpdate()
        {
            // Project stamina after fighter Updates, including frames with menus or pause.
            if (matchActive) RefreshHealth();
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
            var resumeBtn = Find(views["Pause"].transform, "Button RESUME") ?? Find(views["Pause"].transform, "Button RESUME PREVIEW");
            if (resumeBtn != null) resumeBtn.GetComponentInChildren<TextMeshProUGUI>().text = "RESUME";
            ended = paused = knockoutPending = false; matchTime = aiDelay = 0;
            matchMaxCombo = matchCurrentCombo = matchGuardBlocks = matchDamageDealt = 0;
            lastPlayerHitTime = -10f;
            ReleaseControls(); feedback.ClearEffects(); feedback.SetPaused(false);
            exchange.Clear(); timeEffects.ResetRound();
            Show(training ? "Training" : "Battle");
            RefreshHealth();
        }

        private void Pause()
        {
            if (!matchActive || ended) return;
            paused = true;
            ReleaseControls(); player.CancelInput(); opponent.CancelInput();
            feedback.SetPaused(true);
            exchange.Clear(); timeEffects.SetPaused(true);
            Show("Pause");
        }

        private void Resume()
        {
            if (!matchActive || ended) { Navigate("Home"); return; }
            if (physicsFaulted) { ResetMatch(); return; }
            paused = false;
            timeEffects.SetPaused(false);
            feedback.SetPaused(false);
            Show(training ? "Training" : "Battle");
        }

        private void StopMatch()
        {
            ReleaseControls();
            if (training && matchTime > 0) achievementManager?.OnTrainingElapsed(matchTime);
            matchActive = paused = ended = physicsFaulted = knockoutPending = false;
            if (bindingPanel != null) bindingPanel.Close();
            if (savePanel != null) savePanel.Close();
            if (managementPanel != null) managementPanel.Close();
            if (exchange != null) exchange.Clear();
            if (timeEffects != null) timeEffects.ResetRound();
            if (player != null) { player.CancelInput(); player.gameObject.SetActive(false); Destroy(player.gameObject); }
            if (opponent != null) { opponent.CancelInput(); opponent.gameObject.SetActive(false); Destroy(opponent.gameObject); }
            player = opponent = null;
            arena.gameObject.SetActive(false);
            if (feedback != null) { feedback.ClearEffects(); feedback.SetPaused(false); feedback.SetContext(false); }
        }

        private void ReleaseControls()
        {
            leftHeld = rightHeld = jumpHeld = touchGuardHeld = keyboardGuardHeld = false;
            foreach (var controls in combatControls) controls.Release();
            foreach (var screen in screens)
                foreach (var control in screen.GetComponentsInChildren<HeldControl>(true)) control.Release();
        }

        private void OnApplicationFocus(bool focused) { if (!focused && matchActive) Pause(); }
        private void OnApplicationPause(bool suspended) { if (suspended && matchActive) Pause(); }

        private void OnDestroy()
        {
            if (timeEffects != null) timeEffects.ResetRound();
            if (arenaTexture != null) { arenaTexture.Release(); Destroy(arenaTexture); }
        }

        private void RefreshHealth()
        {
            if (player == null || opponent == null) return;
            string ko = knockoutPending && timeEffects.RevealKnockout
                ? RoundResults.Evaluate(player.Health, opponent.Health) == RoundOutcome.Draw ? "DOUBLE KO" : "KO" : "";
            foreach (var controls in combatControls) controls.SetState(player, opponent, timeEffects.Speed, ko, matchTime, CanPlay);
        }

        private void RefreshCombatLabels()
        {
            foreach (var controls in combatControls) controls.Refresh();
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
                { "Static match layout · timer, health and fighters are sample data", "Keyboard A/D, Space, J/K/L/I, SHIFT" },
                { "Example matchup · no countdown or battle is running", "Use A-C to attack / hold D to guard" },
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
            var defeatPreviewBtn = Find(views["Battle"].transform, "Button Preview defeat");
            if (defeatPreviewBtn != null) defeatPreviewBtn.gameObject.SetActive(false);
        }
    }
}
