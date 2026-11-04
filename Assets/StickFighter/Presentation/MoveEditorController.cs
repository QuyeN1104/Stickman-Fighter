using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed class MoveEditorController : MonoBehaviour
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

        private static List<float> SynchronizeFrames(MoveDefinition definition)
        {
            var frameTimes = new List<float>();
            foreach (var track in definition.tracks)
                foreach (var key in track.keys)
                    if (!frameTimes.Contains(key.time)) frameTimes.Add(key.time);
            if (!frameTimes.Contains(definition.duration)) frameTimes.Add(definition.duration);
            frameTimes.Sort();
            if (frameTimes.Count > MoveValidator.LegacyKeysPerTrack)
                throw new ArgumentException("This move has too many independent keys for the Simple editor.");
            foreach (var track in definition.tracks)
                foreach (float time in frameTimes)
                    if (time < track.keys[track.keys.Count - 1].time && !track.keys.Exists(key => key.time == time))
                        throw new ArgumentException("Independent joint timelines require the Advanced editor, which is deferred.");
            var snapshot = MoveFactory.Clone(definition);
            definition.tracks.Clear();
            for (int joint = 0; joint < 12; joint++)
            {
                var track = new JointTrack { joint = (JointId)joint, keys = new List<PoseKey>() };
                foreach (float time in frameTimes)
                {
                    PoseInterpolation interpolation = PoseInterpolation.Smooth;
                    var source = snapshot.tracks.Find(item => item.joint == (JointId)joint);
                    if (source != null)
                        foreach (var key in source.keys)
                            if (key.time <= time) interpolation = key.interpolation;
                    track.keys.Add(new PoseKey { time = time, angle = MoveEvaluator.Sample(snapshot, (JointId)joint, time), interpolation = interpolation });
                }
                definition.tracks.Add(track);
            }
            return frameTimes;
        }

        private void SelectHandle(int index)
        {
            bool changed = selectedHandle != index;
            selectedHandle = index;
            for (int i = 0; i < handles.Length; i++) handles[i].GetChild(0).gameObject.SetActive(i == index);
            RefreshInspector();
            if (changed) Feedback?.Invoke("select");
        }

        private void SetTool(int value)
        {
            bool changed = tool != value;
            EndEdit();
            tool = value;
            string[] names = { "Select", "Rotate", "IK" };
            var toolbar = screen.Find("Floating Pose Tools");
            for (int i = 0; i < names.Length; i++)
                toolbar.Find("Button " + names[i]).GetComponent<UnityEngine.UI.Image>().color = i == tool
                    ? new Color32(255, 232, 59, 255) : new Color32(234, 251, 252, 255);
            if (changed) Feedback?.Invoke("select");
            hintLabel.text = value == 0 ? "Select a handle to inspect its angle." : value == 1
                ? "Rotate: drag around the parent joint. Bone lengths stay fixed."
                : "IK: drag a wrist or ankle. Unreachable targets stop at reach and joint limits.";
        }

        private void BeginHandleDrag(int index, PointerEventData data)
        {
            if (move == null) return;
            playing = false; SelectHandle(index); playTime = times[frame]; Draw(playTime);
            if (index == 6 || tool == 0) return;
            BeginEdit();
            Vector2 position = PointerPose(data);
            Vector2 origin = ParentPoint(index);
            dragStartAngle = Mathf.Atan2(position.y - origin.y, position.x - origin.x) * Mathf.Rad2Deg;
            dragStartValue = angles[(int)HandleJoints[index]];
        }

        private void DragHandle(int index, PointerEventData data)
        {
            if (!editing || index == 6 || tool == 0) return;
            Vector2 target = PointerPose(data);
            if (tool == 2 && (index == 3 || index == 5 || index == 8 || index == 10))
            {
                int side = index == 3 || index == 8 ? -1 : 1;
                bool arm = index == 3 || index == 5;
                JointId upper = arm ? (side < 0 ? JointId.LeftShoulder : JointId.RightShoulder) : (side < 0 ? JointId.LeftHip : JointId.RightHip);
                JointId lower = arm ? (side < 0 ? JointId.LeftElbow : JointId.RightElbow) : (side < 0 ? JointId.LeftKnee : JointId.RightKnee);
                Vector2 root = arm ? points[1] + MovePoseMath.Rotate(new Vector2(side * .06f, 0), angles[(int)JointId.Spine])
                    : new Vector2(side * .07f, 0);
                MovePoseMath.SolveTwoBone(root, target,
                    Vector2.down * (arm ? proportions.UpperArm : proportions.Thigh),
                    Vector2.down * (arm ? proportions.Forearm + FighterProportions.HandLength : proportions.Shin),
                    arm ? angles[(int)JointId.Spine] : 0, upper, lower, angles, proportions);
                SetAngle(upper, angles[(int)upper]); SetAngle(lower, angles[(int)lower]);
            }
            else
            {
                Vector2 origin = ParentPoint(index);
                float direction = Mathf.Atan2(target.y - origin.y, target.x - origin.x) * Mathf.Rad2Deg;
                SetAngle(HandleJoints[index], dragStartValue + Mathf.DeltaAngle(dragStartAngle, direction));
            }
            Draw(times[frame]); RefreshInspector(); RefreshFrames();
            if (tool == 2 && (index == 3 || index == 5 || index == 8 || index == 10))
            {
                ikTarget.gameObject.SetActive(true);
                ikTarget.anchoredPosition = new Vector2(421, -244) + target * 140;
                hintLabel.text = Vector2.Distance(points[index], target) > .04f
                    ? "Target limited by reach or joint angle — bone lengths stay fixed."
                    : "IK target reached · release to commit pose";
            }
        }

        private Vector2 PointerPose(PointerEventData data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(board, data.position, data.pressEventCamera, out Vector2 local);
            return (local - new Vector2(432, -255)) / 140;
        }

        private Vector2 ParentPoint(int index)
        {
            if (index == 0) return MovePoseMath.Rotate(new Vector2(0, proportions.Torso + .02f), angles[(int)JointId.Spine]);
            if (index == 1 || index == 7 || index == 9) return Vector2.zero;
            if (index == 2 || index == 4) return points[1];
            return points[Mathf.Max(0, index - 1)];
        }

        private void SetSelectedAngle(float value)
        {
            if (move == null || selectedHandle == 6 || refreshingInspector || float.IsNaN(value) || float.IsInfinity(value)) return;
            // Slider pointer-down can change its value before the drag helper receives the same event.
            BeginEdit();
            playing = false; SetAngle(HandleJoints[selectedHandle], value); Draw(times[frame]); RefreshFrames(); RefreshInspector();
        }

        private void SetAngle(JointId joint, float value)
        {
            Vector2 limits = JointLimits.Get(joint, proportions);
            move.tracks[(int)joint].keys[frame].angle = Mathf.Clamp(value, limits.x, limits.y);
        }

        private void BeginEdit()
        {
            if (editing || move == null) return;
            beforeEdit = JsonUtility.ToJson(move); editing = true;
        }

        private void EndEdit()
        {
            if (ikTarget != null) ikTarget.gameObject.SetActive(false);
            if (!editing || move == null) return;
            editing = false;
            if (beforeEdit == JsonUtility.ToJson(move)) return;
            undo.Add(beforeEdit);
            if (undo.Count > 32) undo.RemoveAt(0);
            redo.Clear();
            Debug.Assert(MoveValidator.Validate(move, allowLegacyFrames: true) == null, "Editor changes must preserve a valid move snapshot.");
            Feedback?.Invoke("frame");
        }

        private void Change(Action action)
        {
            if (move == null) return;
            EndEdit(); BeginEdit(); action(); EndEdit(); SelectFrame(Mathf.Clamp(frame, 0, times.Count - 1));
        }

        private void Undo()
        {
            EndEdit();
            if (undo.Count == 0) return;
            redo.Add(JsonUtility.ToJson(move));
            Restore(undo[undo.Count - 1]); undo.RemoveAt(undo.Count - 1);
        }

        private void Redo()
        {
            EndEdit();
            if (redo.Count == 0) return;
            undo.Add(JsonUtility.ToJson(move));
            Restore(redo[redo.Count - 1]); redo.RemoveAt(redo.Count - 1);
        }

        private void Restore(string json)
        {
            var candidate = JsonUtility.FromJson<MoveDefinition>(json);
            var candidateTimes = SynchronizeFrames(candidate);
            move = candidate;
            times.Clear(); times.AddRange(candidateTimes);
            SelectFrame(Mathf.Clamp(frame, 0, times.Count - 1));
            Feedback?.Invoke("frame");
        }

        private void AddFrame()
        {
            if (move == null || times.Count >= MoveValidator.MaxFrames)
            { if (hintLabel != null) hintLabel.text = "A move supports at most 20 frames."; return; }
            Change(() =>
            {
                int insertion = Mathf.Min(frame + 1, times.Count - 1);
                float time = (times[insertion - 1] + times[insertion]) * .5f;
                if (time - times[insertion - 1] < .01f) return;
                foreach (var track in move.tracks)
                {
                    PoseKey source = track.keys[frame];
                    track.keys.Insert(insertion, new PoseKey { time = time, angle = source.angle, interpolation = source.interpolation });
                }
                times.Insert(insertion, time); frame = insertion;
            });
        }

        private void CopyPose()
        {
            if (move == null) return;
            copiedPose = new float[12]; copiedTime = times[frame];
            for (int i = 0; i < 12; i++) copiedPose[i] = move.tracks[i].keys[frame].angle;
            hintLabel.text = "Pose copied. Select another frame and choose Paste.";
            Feedback?.Invoke("confirm");
        }

        private void PastePose()
        {
            if (copiedPose == null || copiedTime < 0) return;
            Change(() => { for (int i = 0; i < 12; i++) SetAngle((JointId)i, copiedPose[i]); });
        }

        private void DeleteFrame()
        {
            if (move == null || times.Count <= 2 || frame == 0 || frame == times.Count - 1)
            { hintLabel.text = "Keep the first and final poses; delete a middle pose."; return; }
            Change(() => { foreach (var track in move.tracks) track.keys.RemoveAt(frame); times.RemoveAt(frame); frame--; });
        }

        private void CycleInterpolation()
        {
            Change(() =>
            {
                PoseInterpolation next = (PoseInterpolation)(((int)move.tracks[0].keys[frame].interpolation + 1) % 3);
                foreach (var track in move.tracks) track.keys[frame].interpolation = next;
            });
        }

        private void SelectFrame(int index, bool userAction = false)
        {
            if (move == null || times.Count == 0) return;
            EndEdit(); playing = false; frame = Mathf.Clamp(index, 0, times.Count - 1); playTime = times[frame];
            firstFrame = Mathf.Clamp(frame - 2, 0, Mathf.Max(0, times.Count - 5));
            Draw(playTime); RefreshFrames(); RefreshInspector();
            if (userAction) Feedback?.Invoke("frame");
        }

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

        private void RefreshFrames()
        {
            var sample = new float[12]; var pose = new Vector2[11];
            for (int slot = 0; slot < frameButtons.Length; slot++)
            {
                int index = firstFrame + slot;
                frameButtons[slot].transform.parent.gameObject.SetActive(index < times.Count);
                frameCaptions[slot].gameObject.SetActive(index < times.Count);
                if (index >= times.Count) continue;
                for (int i = 0; i < 12; i++) sample[i] = MoveEvaluator.Sample(move, (JointId)i, times[index]);
                MovePoseMath.Evaluate(sample, pose, proportions); thumbnails[slot].DrawWithProfile(pose, proportions);
                frameButtons[slot].transform.parent.Find("Selected Frame").gameObject.SetActive(index == frame);
                frameCaptions[slot].text = (index + 1) + "  ·  " + times[index].ToString("0.00", CultureInfo.InvariantCulture) + " s";
            }
        }

        private void MakeTimeInput(TextMeshProUGUI original)
        {
            var rect = new GameObject("Frame Hold Seconds", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(original.transform.parent, false);
            rect.anchorMin = original.rectTransform.anchorMin; rect.anchorMax = original.rectTransform.anchorMax;
            rect.pivot = original.rectTransform.pivot; rect.anchoredPosition = original.rectTransform.anchoredPosition; rect.sizeDelta = original.rectTransform.sizeDelta;
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = new Color32(234, 251, 252, 255);
            original.transform.SetParent(rect, false); original.rectTransform.anchorMin = Vector2.zero; original.rectTransform.anchorMax = Vector2.one;
            original.rectTransform.offsetMin = new Vector2(8, 0); original.rectTransform.offsetMax = new Vector2(-8, 0);
            timeInput = rect.gameObject.AddComponent<TMP_InputField>(); timeInput.textViewport = rect;
            timeInput.textComponent = original; timeInput.characterLimit = 5; timeInput.contentType = TMP_InputField.ContentType.DecimalNumber;
            timeInput.onEndEdit.AddListener(text =>
            {
                if (move == null || frame >= times.Count - 1) return;
                if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds) || float.IsNaN(seconds) || float.IsInfinity(seconds))
                { RefreshInspector(); return; }
                float oldHold = times[frame + 1] - times[frame];
                float duration = Mathf.Clamp(move.duration + Mathf.Clamp(seconds, .02f, 2f) - oldHold, .2f, 2f);
                float difference = duration - move.duration;
                Change(() =>
                {
                    for (int i = frame + 1; i < times.Count; i++)
                    {
                        times[i] = i == times.Count - 1 ? duration : times[i] + difference;
                        foreach (var track in move.tracks) track.keys[i].time = times[i];
                    }
                    move.duration = duration;
                });
            });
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

        internal sealed class PoseDrawing
        {
            private static readonly int[] From = { 6, 1, 1, 2, 1, 4, 6, 7, 6, 9 };
            private static readonly int[] To = { 1, 0, 2, 3, 4, 5, 7, 8, 9, 10 };
            private readonly RectTransform[] lines = new RectTransform[10];
            private readonly RectTransform head;
            private readonly float scale;
            private readonly Vector2 origin;

            public PoseDrawing(Transform parent, string name, float pixelsPerUnit, Vector2 center, Color color)
            {
                scale = pixelsPerUnit; origin = center;
                var root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(parent, false); root.anchorMin = root.anchorMax = new Vector2(0, 1); root.pivot = new Vector2(0, 1); root.anchoredPosition = Vector2.zero;
                for (int i = 0; i < lines.Length; i++) lines[i] = Shape(root, "Bone", color);
                head = Shape(root, "Head", color);
                var marker = parent.GetComponentInChildren<UIReview.UiReviewJointTarget>(true);
                if (marker != null) head.GetComponent<UnityEngine.UI.Image>().sprite = marker.transform.GetChild(1).GetComponent<UnityEngine.UI.Image>().sprite;
                else
                {
                    var circle = parent.GetComponentInParent<Canvas>().GetComponentInChildren<UIReview.UiReviewJointTarget>(true);
                    if (circle != null) head.GetComponent<UnityEngine.UI.Image>().sprite = circle.transform.GetChild(1).GetComponent<UnityEngine.UI.Image>().sprite;
                }
            }

            public void Draw(Vector2[] points) { DrawWithProfile(points, null); }

            public void DrawWithProfile(Vector2[] points, FighterProportions profile)
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    Vector2 start = origin + points[From[i]] * scale, end = origin + points[To[i]] * scale;
                    Vector2 delta = end - start;
                    lines[i].anchoredPosition = start; lines[i].sizeDelta = new Vector2(delta.magnitude, scale * (profile != null ? profile.Width : .12f));
                    lines[i].localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                }
                head.anchoredPosition = origin + points[0] * scale;
                head.pivot = new Vector2(.5f, .5f); head.sizeDelta = Vector2.one * scale * (profile != null ? profile.Head : .48f);
            }

            private static RectTransform Shape(Transform parent, string name, Color color)
            {
                var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, .5f);
                var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = color; image.raycastTarget = false;
                return rect;
            }
        }
    }
}
