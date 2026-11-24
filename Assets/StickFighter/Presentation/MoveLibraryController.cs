using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace StickFighter
{
    public sealed class MoveLibraryController : MonoBehaviour
    {
        public event Action<MoveDefinition> EditRequested;
        public event Action<MoveDefinition> AssignRequested, CopyRequested, DeleteRequested;
        public event Action<string> Feedback;
        private readonly List<MoveDefinition> moves = new List<MoveDefinition>();
        private readonly List<MoveDefinition> filtered = new List<MoveDefinition>();
        private readonly Transform[] cards = new Transform[4];
        private readonly TextMeshProUGUI[] names = new TextMeshProUGUI[4], durations = new TextMeshProUGUI[4], kinds = new TextMeshProUGUI[4];
        private readonly MoveEditorController.PoseDrawing[] drawings = new MoveEditorController.PoseDrawing[4];
        private readonly float[] angles = new float[12];
        private readonly Vector2[] points = new Vector2[11];
        private Transform screen, detail;
        private TextMeshProUGUI summary, detailName, detailKind, detailDuration, assignedLabel, guardStats;
        private MoveEditorController.PoseDrawing detailDrawing;
        private UnityEngine.UI.Button nextPage;
        private UnityEngine.UI.Button copyButton;
        private string[] skillIds, guardIds;
        private GuardSettings guardSettings = new GuardSettings();
        private int filter, page, selected;

        private FighterProportions proportions = new FighterProportions();
        private UnityEngine.UI.Button guardFilter;
        public void SetProportions(FighterProportions value) { proportions = value ?? new FighterProportions(); }
        public void SetGuardSettings(GuardSettings value) { guardSettings = value ?? new GuardSettings(); }

        public void Initialize(Transform libraryScreen)
        {
            screen = libraryScreen;
            string[] originalNames = { "Straight punch", "Front kick", "Quick jab", "Custom kick" };
            string[] originalDurations = { "0.64 s", "0.70 s", "0.48 s", "0.82 s" };
            var gallery = screen.Find("Gallery");
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cards[i] = gallery.Find(originalNames[i] + "Card");
                var button = cards[i].Find("Button ").GetComponent<UnityEngine.UI.Button>();
                Reset(button, () => Select(page * 4 + index));
                names[i] = Text(button.transform, originalNames[i]);
                durations[i] = Text(button.transform, originalDurations[i]);
                kinds[i] = Text(button.transform, i < 2 ? "TEMPLATE" : "YOUR MOVE");
                foreach (Transform child in button.transform)
                    if (child.name.StartsWith("Stickman ", StringComparison.Ordinal)) child.gameObject.SetActive(false);
                drawings[i] = new MoveEditorController.PoseDrawing(button.transform, "Move Pose", 38,
                    new Vector2(72, -100), new Color32(6, 29, 73, 255));
                if (i > 0) screen.Find(originalNames[i] + "Details").gameObject.SetActive(false);
            }
            detail = screen.Find("Straight punchDetails");
            detailName = Text(detail, "Straight punch");
            detailKind = Text(detail, "Template  ·  Sample move");
            detailDuration = Text(detail, "0.64 s");
            foreach (Transform child in detail)
                if (child.name.StartsWith("Stickman ", StringComparison.Ordinal)) child.gameObject.SetActive(false);
            float width = ((RectTransform)detail).rect.width;
            if (width <= 0f) width = 520f;
            detailDrawing = new MoveEditorController.PoseDrawing(detail, "Selected Move Pose", 30,
                new Vector2(width * .5f, -65), GameplayUi.Navy);
            PlaceText(detailName, 20, 108, width - 40, 42, 28);
            PlaceText(detailKind, 20, 150, 110, 28, 18);
            PlaceText(detailDuration, 130, 150, width - 150, 28, 18);
            assignedLabel = GameplayUi.Text(detail, "Assigned controls", "", 20, 178, width - 40, 42, detailName.font, 17);
            guardStats = GameplayUi.Text(detail, "Guard stamina profile", "", 20, 220, width - 40, 40, detailName.font, 17);
            var edit = detail.Find("Button EDIT").GetComponent<UnityEngine.UI.Button>();
            Reset(edit, () =>
            {
                if (Selected != null) EditRequested?.Invoke(MoveFactory.Clone(Selected));
            });
            var assign = detail.Find("Button EQUIP").GetComponent<UnityEngine.UI.Button>();
            assign.GetComponentInChildren<TextMeshProUGUI>(true).text = "ASSIGN";
            Reset(assign, () => { if (Selected != null) AssignRequested?.Invoke(MoveFactory.Clone(Selected)); });
            var obsolete = detail.Find("Button EQUIP B");
            if (obsolete != null) obsolete.gameObject.SetActive(false);
            var shape = assign.GetComponent<UnityEngine.UI.Image>().sprite;
            float actionWidth = (width - 64f) * .5f;
            PlaceAction(edit, 24, 86, actionWidth);
            PlaceAction(assign, 40 + actionWidth, 86, actionWidth);
            copyButton = GameplayUi.Button(detail, "Button COPY", "COPY", 0, 0, actionWidth, 54, detailName.font, Color.white, shape);
            var delete = GameplayUi.Button(detail, "Button DELETE", "DELETE", 0, 0, actionWidth, 54, detailName.font, Color.white, shape);
            delete.GetComponentInChildren<TextMeshProUGUI>(true).color = GameplayUi.HealthRed;
            PlaceAction(copyButton, 24, 20, actionWidth);
            PlaceAction(delete, 40 + actionWidth, 20, actionWidth);
            copyButton.onClick.AddListener(() => { if (Selected != null) CopyRequested?.Invoke(MoveFactory.Clone(Selected)); });
            delete.onClick.AddListener(() => { if (Selected != null) DeleteRequested?.Invoke(MoveFactory.Clone(Selected)); });
            Bind("ALL", () => Filter(0)); Bind("PUNCHES", () => Filter(1)); Bind("KICKS", () => Filter(2));
            var kickFilter = screen.Find("Button KICKS").GetComponent<UnityEngine.UI.Button>();
            var original = (RectTransform)kickFilter.transform;
            guardFilter = GameplayUi.Button(screen, "Button GUARDS", "GUARDS", 0, 0, original.sizeDelta.x, original.sizeDelta.y,
                kickFilter.GetComponentInChildren<TextMeshProUGUI>().font, Color.white, kickFilter.GetComponent<UnityEngine.UI.Image>().sprite);
            var guardRect = (RectTransform)guardFilter.transform;
            guardRect.anchorMin = original.anchorMin; guardRect.anchorMax = original.anchorMax; guardRect.pivot = original.pivot;
            guardRect.anchoredPosition = original.anchoredPosition + Vector2.right * (original.sizeDelta.x + 12);
            guardFilter.onClick.AddListener(() => Filter(3));
            var legacyPage = screen.Find("Button Preview empty library");
            if (legacyPage != null) nextPage = legacyPage.GetComponent<UnityEngine.UI.Button>();
            else nextPage = GameplayUi.Button(screen, "Button NEXT PAGE", "NEXT >", 0, 0, 132f, original.sizeDelta.y,
                kickFilter.GetComponentInChildren<TextMeshProUGUI>().font, Color.white, kickFilter.GetComponent<UnityEngine.UI.Image>().sprite);
            var pageRect = (RectTransform)nextPage.transform;
            pageRect.anchorMin = guardRect.anchorMin; pageRect.anchorMax = guardRect.anchorMax; pageRect.pivot = guardRect.pivot;
            pageRect.anchoredPosition = guardRect.anchoredPosition + Vector2.right * (guardRect.sizeDelta.x + 12);
            nextPage.GetComponentInChildren<TextMeshProUGUI>().text = "NEXT >";
            Reset(nextPage, () =>
            {
                int count = Mathf.Max(1, (filtered.Count + 3) / 4);
                page = (page + 1) % count; selected = page * 4; Draw(); Feedback?.Invoke("select");
            });
            summary = TryText(screen, "Showing all sample moves") ?? TryText(screen, "");
            var sampleTitle = TryText(screen, "SAMPLE LIBRARY");
            if (sampleTitle != null) sampleTitle.text = "LOCAL MOVE LIBRARY";
        }

        public void Refresh(List<MoveDefinition> definitions, string[] skills, string[] guards, string focusId = null)
        {
            string selectedId = focusId ?? Selected?.id;
            skillIds = skills == null ? null : (string[])skills.Clone();
            guardIds = guards == null ? null : (string[])guards.Clone();
            moves.Clear();
            if (definitions != null)
                foreach (var definition in definitions)
                    if (MoveValidator.Validate(definition, allowLegacyFrames: true) == null) moves.Add(MoveFactory.Clone(definition));
            Refilter();
            if (focusId != null && !filtered.Exists(move => move.id == focusId))
            { filter = 0; Refilter(); }
            int oldSelection = selectedId == null ? -1 : filtered.FindIndex(move => move.id == selectedId);
            if (oldSelection >= 0) { selected = oldSelection; page = selected / 4; }
            else
            {
                page = Mathf.Clamp(page, 0, Mathf.Max(0, (filtered.Count - 1) / 4));
                selected = page * 4;
            }
            Draw();
        }

        private MoveDefinition Selected => selected >= 0 && selected < filtered.Count ? filtered[selected] : null;

        private void Filter(int value)
        {
            filter = value; page = 0; selected = 0; Refilter(); Draw(); Feedback?.Invoke("select");
        }

        private void Refilter()
        {
            filtered.Clear();
            foreach (var move in moves)
                if (filter == 0 || filter == 1 && move.kind == MoveKind.Punch || filter == 2 && move.kind == MoveKind.Kick || filter == 3 && move.kind == MoveKind.Guard)
                    filtered.Add(move);
        }

        private void Select(int index)
        {
            if (index < 0 || index >= filtered.Count) return;
            selected = index; Draw(); Feedback?.Invoke("select");
        }

        private void Draw()
        {
            Debug.Assert(page >= 0 && page * 4 <= Mathf.Max(0, filtered.Count - 1), "The library page must point at an existing move or the empty first page.");
            screen.Find("AllSelected").gameObject.SetActive(filter == 0);
            screen.Find("PunchesSelected").gameObject.SetActive(filter == 1);
            screen.Find("KicksSelected").gameObject.SetActive(filter == 2);
            if (guardFilter != null) guardFilter.GetComponent<UnityEngine.UI.Image>().color = filter == 3 ? GameplayUi.Yellow : Color.white;
            for (int i = 0; i < cards.Length; i++)
            {
                int index = page * 4 + i;
                bool visible = index < filtered.Count;
                cards[i].gameObject.SetActive(visible);
                if (!visible) continue;
                var move = filtered[index];
                names[i].text = move.name;
                durations[i].text = move.duration.ToString("0.00", CultureInfo.InvariantCulture) + " s / " + MoveValidator.FrameCount(move) + "/20 frames";
                kinds[i].text = move.kind.ToString().ToUpperInvariant();
                cards[i].Find("Selection").gameObject.SetActive(index == selected);
                DrawPose(drawings[i], move);
            }
            int pages = Mathf.Max(1, (filtered.Count + 3) / 4);
            summary.text = moves.Count + "/50 saved / " + filtered.Count + " shown / Page " + (page + 1) + "/" + pages;
            summary.enableAutoSizing = true; summary.fontSizeMin = 16; summary.fontSizeMax = 23;
            nextPage.interactable = pages > 1;
            detail.gameObject.SetActive(Selected != null);
            if (Selected == null) return;
            detailName.text = Selected.name;
            detailKind.text = Selected.kind.ToString().ToUpperInvariant();
            detailDuration.text = Selected.duration.ToString("0.00", CultureInfo.InvariantCulture) + " s / " + MoveValidator.FrameCount(Selected) + "/20 frames";
            var assigned = SkillLoadout.AssignedLabels(Selected.id, skillIds, guardIds);
            int shown = Math.Min(assigned.Length, 3);
            var visibleLabels = new string[shown]; Array.Copy(assigned, visibleLabels, shown);
            assignedLabel.text = assigned.Length == 0 ? "NOT ASSIGNED" : "USED: " + string.Join(", ", visibleLabels)
                + (assigned.Length > shown ? " (+" + (assigned.Length - shown) + ")" : "");
            float complexity = Selected.kind == MoveKind.Guard ? GuardRules.Complexity(Selected, proportions) : 0;
            guardStats.text = Selected.kind != MoveKind.Guard ? "" : float.IsInfinity(complexity)
                ? "REDUCE TO 20 FRAMES BEFORE USE" : "ENTRY ~"
                    + (complexity * guardSettings.StaminaPerUnit).ToString("0.00") + " ST FROM NEUTRAL\nHOLD +"
                    + GuardRules.HeldRecovery(complexity, guardSettings).ToString("0.00") + " ST/s";
            copyButton.interactable = moves.Count < MoveValidator.MaxMoves && MoveValidator.Validate(Selected) == null;
            DrawPose(detailDrawing, Selected);
        }

        private void DrawPose(MoveEditorController.PoseDrawing drawing, MoveDefinition definition)
        {
            for (int i = 0; i < 12; i++) angles[i] = MoveEvaluator.Sample(definition, (JointId)i, definition.duration * .5f);
            MovePoseMath.Evaluate(angles, points, proportions); drawing.DrawWithProfile(points, proportions);
        }

        private static void PlaceAction(UnityEngine.UI.Button button, float x, float y, float width)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, 54);
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(6, 3); label.rectTransform.offsetMax = new Vector2(-6, -3);
        }

        private static void PlaceText(TextMeshProUGUI text, float x, float y, float width, float height, float size)
        {
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
            text.enableAutoSizing = true; text.fontSizeMin = 14; text.fontSizeMax = size;
        }

        private void Bind(string label, Action callback)
        {
            Reset(screen.Find("Button " + label).GetComponent<UnityEngine.UI.Button>(), callback);
        }

        private static void Reset(UnityEngine.UI.Button button, Action callback)
        {
            var link = button.GetComponent<UIReview.UiReviewLink>();
            if (link != null) link.enabled = false;
            button.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            button.onClick.AddListener(() => callback());
        }

        private static TextMeshProUGUI TryText(Transform root, string text)
        {
            foreach (var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (label.name == "Text " + text) return label;
            return null;
        }

        private static TextMeshProUGUI Text(Transform root, string text)
        {
            return TryText(root, text) ?? throw new InvalidOperationException("Missing library label: " + text);
        }
    }
}
