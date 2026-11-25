using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed partial class MoveEditorController : MonoBehaviour
    {
        public event Action TestRequested;
        public event Action SaveRequested;
        public event Action BackRequested;
        public event Action<string> Feedback;
        public bool IsDirty => move != null && JsonUtility.ToJson(move) != savedJson;

        private static readonly JointId[] HandleJoints = { JointId.Neck, JointId.Spine, JointId.LeftShoulder,
            JointId.LeftElbow, JointId.RightShoulder, JointId.RightElbow, JointId.Spine, JointId.LeftHip,
            JointId.LeftKnee, JointId.RightHip, JointId.RightKnee };
        private static readonly string[] HandleNames = { "Head", "Neck", "Left elbow", "Left wrist", "Right elbow",
            "Right wrist", "Root", "Left knee", "Left ankle", "Right knee", "Right ankle" };
        private readonly List<string> undo = new List<string>();
        private readonly List<string> redo = new List<string>();
        private readonly List<float> times = new List<float>();
        private readonly float[] angles = new float[12];
        private readonly Vector2[] points = new Vector2[11];
        private readonly RectTransform[] handles = new RectTransform[11];
        private readonly UnityEngine.UI.Button[] frameButtons = new UnityEngine.UI.Button[5];
        private readonly TextMeshProUGUI[] frameCaptions = new TextMeshProUGUI[5];
        private readonly PoseDrawing[] thumbnails = new PoseDrawing[5];
        private Transform screen;
        private RectTransform board;
        private MoveDefinition move;
        private PoseDrawing drawing;
        private PoseDrawing priorDrawing;
        private RectTransform ikTarget;
        private readonly float[] priorAngles = new float[12];
        private readonly Vector2[] priorPoints = new Vector2[11];
        private UnityEngine.UI.Slider angleSlider;
        private TMP_InputField timeInput;
        private TextMeshProUGUI selectedLabel, angleLabel, frameLabel, clockLabel, titleLabel, hintLabel;
        private string savedJson, beforeEdit;
        private float copiedTime = -1, playTime, dragStartAngle, dragStartValue;
        private float[] copiedPose;
        private int frame, selectedHandle = 5, tool = 1, firstFrame;
        private bool playing, looping = true, editing, refreshingInspector;

        private FighterProportions proportions = new FighterProportions();
        private UnityEngine.UI.Button addFrameButton;
        private readonly UnityEngine.UI.Button[] typeButtons = new UnityEngine.UI.Button[3];
        private TextMeshProUGUI guardCostLabel;
        private GuardSettings guardSettings = new GuardSettings();
        public void SetProportions(FighterProportions value) { proportions = value ?? new FighterProportions(); }
        public void SetGuardSettings(GuardSettings value) { guardSettings = value ?? new GuardSettings(); }

        public void Initialize(Transform simpleScreen)
        {
            screen = simpleScreen;
            board = screen.Find("PoseCanvas") as RectTransform;
            if (board == null) throw new InvalidOperationException("Simple editor PoseCanvas is missing.");
            foreach (var link in screen.GetComponentsInChildren<UIReview.UiReviewLink>(true)) link.enabled = false;
            foreach (var button in screen.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                button.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                button.interactable = false;
            }
            foreach (Transform child in board)
                if (child.name.StartsWith("Stickman ", StringComparison.Ordinal)) child.gameObject.SetActive(false);
            priorDrawing = new PoseDrawing(board, "Previous Pose", 140, new Vector2(432, -255), new Color32(8, 127, 155, 36));
            drawing = new PoseDrawing(board, "Editable Pose", 140, new Vector2(432, -255), new Color32(6, 29, 73, 255));
            for (int i = 0; i < handles.Length; i++)
            {
                int index = i;
                handles[i] = board.Find(HandleNames[i] + " Handle") as RectTransform;
                if (handles[i] == null) throw new InvalidOperationException("Missing joint handle: " + HandleNames[i]);
                handles[i].SetAsLastSibling();
                var button = handles[i].GetComponent<UnityEngine.UI.Button>();
                button.interactable = true;
                button.onClick.AddListener(() => SelectHandle(index));
                var drag = handles[i].gameObject.AddComponent<MoveEditorDrag>();
                drag.Pressed = data => BeginHandleDrag(index, data);
                drag.Dragged = data => DragHandle(index, data);
                drag.Released = EndEdit;
            }
            ikTarget = Instantiate(handles[0].GetChild(0).gameObject, board, false).GetComponent<RectTransform>();
            ikTarget.name = "IK Reach Target";
            ikTarget.sizeDelta = new Vector2(22, 22);
            ikTarget.GetComponent<Image>().raycastTarget = false;
            ikTarget.gameObject.SetActive(false);
            Transform inspector = screen.Find("Properties");
            selectedLabel = FindText(inspector, "Right wrist");
            angleLabel = FindText(inspector, "42°");
            SetText(inspector, "Angle (sample)", "Angle offset");
            SetText(inspector, "Selection preview", "Drag a handle or adjust its angle");
            angleSlider = inspector.Find("AngleSlider").GetComponent<UnityEngine.UI.Slider>();
            angleSlider.onValueChanged = new UnityEngine.UI.Slider.SliderEvent();
            angleSlider.onValueChanged.AddListener(SetSelectedAngle);
            var sliderDrag = angleSlider.gameObject.AddComponent<MoveEditorDrag>();
            sliderDrag.Pressed = _ => BeginEdit();
            sliderDrag.Released = EndEdit;
            Bind(inspector, "Reset joint", () => Change(() => SetAngle(HandleJoints[selectedHandle], 0)));
            Bind(screen, "< Back", () => BackRequested?.Invoke());
            Bind(screen, "Test", () => { EndEdit(); playing = false; TestRequested?.Invoke(); });
            Bind(screen, "Save", () => { EndEdit(); playing = false; SaveRequested?.Invoke(); });
            Bind(screen, "Undo", Undo);
            Bind(screen, "Redo", Redo);
            Bind(screen, "+ Frame", AddFrame);
            Bind(screen, "Copy", CopyPose);
            Bind(screen, "Paste", PastePose);
            Bind(screen, "Delete", DeleteFrame);
            Bind(screen, "<", () => SelectFrame(Mathf.Max(0, frame - 1), true));
            Bind(screen, ">", () => SelectFrame(Mathf.Min(times.Count - 1, frame + 1), true));
            Bind(screen, "Play", () => { EndEdit(); playing = !playing; playTime = times[frame]; Feedback?.Invoke("play"); });
            Bind(screen, "Loop", () => { looping = !looping; Caption("Loop", looping ? "Loop on" : "Loop off"); Feedback?.Invoke("select"); });
            Bind(screen, "Smooth", CycleInterpolation);
            Bind(screen, "Fit", () => { board.localScale = Vector3.one; });
            Bind(screen, "Joints", ToggleHandles);
            Bind(screen, "Advanced", () => { hintLabel.text = "Advanced editing is planned for a later release."; });
            Bind(screen.Find("Floating Pose Tools"), "Select", () => SetTool(0));
            Bind(screen.Find("Floating Pose Tools"), "Rotate", () => SetTool(1));
            Bind(screen.Find("Floating Pose Tools"), "IK", () => SetTool(2));
            titleLabel = FindText(screen, "Straight punch");
            frameLabel = FindText(screen, "Frame 3 of 5");
            clockLabel = FindText(screen, "0.24 / 0.64 s");
            hintLabel = FindText(screen, "Select handles to preview");
            hintLabel.text = "Rotate: drag around a joint · IK: drag a hand or foot · drag time to scrub";
            SetText(screen, "UI PREVIEW", "MOVE EDITOR");
            SetText(screen, "60 fps", "POSE PREVIEW");
            var scrub = clockLabel.gameObject.AddComponent<MoveEditorDrag>();
            clockLabel.raycastTarget = true;
            float scrubStart = 0, pointerStart = 0;
            scrub.Pressed = data => { playing = false; scrubStart = playTime; pointerStart = data.position.x; };
            scrub.Dragged = data => { playTime = Mathf.Clamp(scrubStart + (data.position.x - pointerStart) / 300f * move.duration, 0, move.duration); Draw(playTime); };
            MakeTimeInput(FindText(screen, "Holds 0.12"));
            frameLabel.enableAutoSizing = true; frameLabel.fontSizeMin = 18; frameLabel.fontSizeMax = 25;
            addFrameButton = OfflineGameController.Find(screen, "Button + Frame").GetComponent<UnityEngine.UI.Button>();
            for (int i = 0; i < typeButtons.Length; i++)
            {
                var kind = (MoveKind)i;
                typeButtons[i] = GameplayUi.Button(screen, "Move Type " + kind, kind.ToString().ToUpperInvariant(),
                    990 + i * 88, 22, 82, 48, titleLabel.font, GameplayUi.Mist);
                typeButtons[i].onClick.AddListener(() => { if (move != null) Change(() => move.kind = kind); });
            }
            guardCostLabel = GameplayUi.Text(screen, "Guard Movement Cost", "", 1160, 628, 405, 60, titleLabel.font, 18);
            for (int i = 0; i < frameButtons.Length; i++)
            {
                int slot = i;
                Transform card = screen.Find("Frame " + (i + 1));
                frameButtons[i] = card.Find("Button ").GetComponent<UnityEngine.UI.Button>();
                foreach (Transform child in frameButtons[i].transform) child.gameObject.SetActive(false);
                thumbnails[i] = new PoseDrawing(frameButtons[i].transform, "Pose Thumbnail", 30, new Vector2(112, -70), new Color32(6, 29, 73, 255));
                frameButtons[i].interactable = true;
                frameButtons[i].onClick.AddListener(() => SelectFrame(firstFrame + slot, true));
                string[] names = { "Ready", "Wind up", "Strike", "Follow", "Recover" };
                frameCaptions[i] = FindText(screen, names[i]);
            }
        }

        public void Open(MoveDefinition definition)
        {
            string error = MoveValidator.Validate(definition, allowLegacyFrames: true);
            if (error != null) throw new ArgumentException(error, nameof(definition));
            var candidate = MoveFactory.Clone(definition);
            var candidateTimes = SynchronizeFrames(candidate);
            move = candidate;
            times.Clear(); times.AddRange(candidateTimes);
            undo.Clear(); redo.Clear();
            editing = false; beforeEdit = null;
            playing = false; frame = 0; copiedPose = null; copiedTime = -1;
            savedJson = JsonUtility.ToJson(move);
            titleLabel.text = move.name;
            SelectFrame(0);
            SetTool(tool);
        }

        public MoveDefinition Snapshot()
        {
            EndEdit();
            string error = MoveValidator.Validate(move);
            if (error != null) throw new InvalidOperationException(error);
            return MoveFactory.Clone(move);
        }

        public void MarkSaved() { savedJson = JsonUtility.ToJson(move); }

        private void Update()
        {
            if (move == null || screen == null || !screen.gameObject.activeInHierarchy) return;
            if (!playing) return;
            playTime += Time.unscaledDeltaTime;
            if (playTime >= move.duration)
            {
                playTime = looping ? playTime % move.duration : move.duration;
                if (!looping) playing = false;
            }
            Draw(playTime);
        }

        private void OnDisable() { playing = false; EndEdit(); }

        private void Draw(float time)
        {
            float previousTime = times[Mathf.Max(0, frame - 1)];
            for (int i = 0; i < priorAngles.Length; i++) priorAngles[i] = MoveEvaluator.Sample(move, (JointId)i, previousTime);
            MovePoseMath.Evaluate(priorAngles, priorPoints, proportions);
            priorDrawing.DrawWithProfile(priorPoints, proportions);
            for (int i = 0; i < angles.Length; i++) angles[i] = MoveEvaluator.Sample(move, (JointId)i, time);
            MovePoseMath.Evaluate(angles, points, proportions);
            drawing.DrawWithProfile(points, proportions);
            for (int i = 0; i < handles.Length; i++) handles[i].anchoredPosition = new Vector2(408, -231) + points[i] * 140;
            clockLabel.text = time.ToString("0.00", CultureInfo.InvariantCulture) + " / " + move.duration.ToString("0.00", CultureInfo.InvariantCulture) + " s";
        }

        private void RefreshInspector()
        {
            if (move == null) return;
            JointId joint = HandleJoints[selectedHandle];
            float value = move.tracks[(int)joint].keys[frame].angle;
            Vector2 limits = JointLimits.Get(joint, proportions);
            refreshingInspector = true;
            angleSlider.minValue = limits.x; angleSlider.maxValue = limits.y;
            angleSlider.SetValueWithoutNotify(value); angleSlider.interactable = selectedHandle != 6;
            refreshingInspector = false;
            selectedLabel.text = HandleNames[selectedHandle];
            angleLabel.text = selectedHandle == 6 ? "Fixed" : value.ToString("0") + "°";
            var parent = FindText(screen.Find("Properties"), "Right elbow");
            if (parent != null) parent.text = joint.ToString();
            frameLabel.text = "Frame " + (frame + 1) + "/" + times.Count + " (max 20)";
            if (addFrameButton != null) addFrameButton.interactable = times.Count < MoveValidator.MaxFrames;
            for (int i = 0; i < typeButtons.Length; i++)
                if (typeButtons[i] != null) typeButtons[i].GetComponent<UnityEngine.UI.Image>().color = (int)move.kind == i ? GameplayUi.Yellow : GameplayUi.Mist;
            if (guardCostLabel != null)
            {
                float complexity = move.kind == MoveKind.Guard ? GuardRules.Complexity(move, proportions) : 0;
                guardCostLabel.text = move.kind != MoveKind.Guard ? "" : float.IsInfinity(complexity)
                    ? "Reduce this move to 20 frames before use." : "ENTRY ~"
                        + (complexity * guardSettings.StaminaPerUnit).ToString("0.00") + " ST FROM NEUTRAL\nHOLD +"
                        + GuardRules.HeldRecovery(complexity, guardSettings).ToString("0.00") + " ST/s / HEAD 100%";
            }
            float hold = frame < times.Count - 1 ? times[frame + 1] - times[frame] : 0;
            timeInput.SetTextWithoutNotify(hold.ToString("0.00", CultureInfo.InvariantCulture));
            timeInput.interactable = frame < times.Count - 1;
            Caption("Smooth", move.tracks[0].keys[frame].interpolation.ToString());
        }

        private void ToggleHandles()
        {
            bool show = !handles[0].gameObject.activeSelf;
            foreach (var handle in handles) handle.gameObject.SetActive(show);
            Feedback?.Invoke("select");
        }

        private static TextMeshProUGUI FindText(Transform root, string prefix)
        {
            foreach (var text in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (text.gameObject.name.StartsWith("Text " + prefix, StringComparison.Ordinal)) return text;
            return null;
        }

        private static void SetText(Transform root, string prefix, string text)
        {
            var label = FindText(root, prefix);
            if (label != null) label.text = text;
        }

        private static void Bind(Transform root, string label, Action callback)
        {
            var target = root.Find("Button " + label);
            if (target == null) throw new InvalidOperationException("Missing editor button: " + label);
            var button = target.GetComponent<UnityEngine.UI.Button>();
            button.interactable = true; button.onClick.AddListener(() => callback());
        }

        private void Caption(string buttonName, string caption)
        {
            var button = screen.Find("Button " + buttonName);
            if (button != null) button.GetComponentInChildren<TextMeshProUGUI>().text = caption;
        }
    }
}
