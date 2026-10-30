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
        public event Action<MoveDefinition, int> EquipRequested;
        public event Action<string> Feedback;
        private readonly List<MoveDefinition> moves = new List<MoveDefinition>();
        private readonly List<MoveDefinition> filtered = new List<MoveDefinition>();
        private readonly Transform[] cards = new Transform[4];
        private readonly TextMeshProUGUI[] names = new TextMeshProUGUI[4], durations = new TextMeshProUGUI[4], kinds = new TextMeshProUGUI[4];
        private readonly MoveEditorController.PoseDrawing[] drawings = new MoveEditorController.PoseDrawing[4];
        private readonly float[] angles = new float[12];
        private readonly Vector2[] points = new Vector2[11];
        private Transform screen, detail;
        private TextMeshProUGUI summary, detailName, detailKind, detailDuration, slotA, slotB;
        private MoveEditorController.PoseDrawing detailDrawing;
        private UnityEngine.UI.Button nextPage;
        private int filter, page, selected;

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
            detailDrawing = new MoveEditorController.PoseDrawing(detail, "Selected Move Pose", 55,
                new Vector2(258, -140), new Color32(6, 29, 73, 255));
            Reset(detail.Find("Button EDIT").GetComponent<UnityEngine.UI.Button>(), () =>
            {
                if (Selected != null) EditRequested?.Invoke(MoveFactory.Clone(Selected));
            });
            var equipA = detail.Find("Button EQUIP").GetComponent<UnityEngine.UI.Button>();
            var equipB = Instantiate(equipA.gameObject, detail, false).GetComponent<UnityEngine.UI.Button>();
            equipB.name = "Button EQUIP B";
            var rectA = (RectTransform)equipA.transform;
            rectA.sizeDelta = new Vector2(106, rectA.sizeDelta.y);
            var rectB = (RectTransform)equipB.transform;
            rectB.sizeDelta = new Vector2(106, rectB.sizeDelta.y);
            rectB.anchoredPosition = rectA.anchoredPosition + new Vector2(116, 0);
            equipA.GetComponentInChildren<TextMeshProUGUI>().text = "A";
            equipB.GetComponentInChildren<TextMeshProUGUI>().text = "B";
            Reset(equipA, () => Equip(0));
            Reset(equipB, () => Equip(1));
            Bind("ALL", () => Filter(0)); Bind("PUNCHES", () => Filter(1)); Bind("KICKS", () => Filter(2));
            nextPage = screen.Find("Button Preview empty library").GetComponent<UnityEngine.UI.Button>();
            nextPage.GetComponentInChildren<TextMeshProUGUI>().text = "NEXT PAGE  >";
            Reset(nextPage, () =>
            {
                int count = Mathf.Max(1, (filtered.Count + 3) / 4);
                page = (page + 1) % count; selected = page * 4; Draw(); Feedback?.Invoke("select");
            });
            summary = Text(screen, "Showing all sample moves");
            Text(screen, "SAMPLE LIBRARY").text = "LOCAL MOVE LIBRARY";
            slotA = Text(screen.Find("TrainingLoadout"), "A  ·  Quick jab");
            slotB = Text(screen.Find("TrainingLoadout"), "B  ·  Front kick");
        }

        public void Refresh(List<MoveDefinition> definitions, string slotAName, string slotBName)
        {
            string selectedId = Selected?.id;
            moves.Clear();
            if (definitions != null)
                foreach (var definition in definitions)
                    if (MoveValidator.Validate(definition) == null) moves.Add(MoveFactory.Clone(definition));
            slotA.text = "A  ·  " + slotAName; slotB.text = "B  ·  " + slotBName;
            Refilter();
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

        private void Equip(int slot)
        {
            if (Selected != null) EquipRequested?.Invoke(MoveFactory.Clone(Selected), slot);
        }

        private void Filter(int value)
        {
            filter = value; page = 0; selected = 0; Refilter(); Draw(); Feedback?.Invoke("select");
        }

        private void Refilter()
        {
            filtered.Clear();
            foreach (var move in moves)
                if (filter == 0 || filter == 1 && move.kind == MoveKind.Punch || filter == 2 && move.kind == MoveKind.Kick)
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
            for (int i = 0; i < cards.Length; i++)
            {
                int index = page * 4 + i;
                bool visible = index < filtered.Count;
                cards[i].gameObject.SetActive(visible);
                if (!visible) continue;
                var move = filtered[index];
                names[i].text = move.name;
                durations[i].text = move.duration.ToString("0.00", CultureInfo.InvariantCulture) + " s";
                kinds[i].text = move.kind == MoveKind.Punch ? "PUNCH" : "KICK";
                cards[i].Find("Selection").gameObject.SetActive(index == selected);
                DrawPose(drawings[i], move);
            }
            int pages = Mathf.Max(1, (filtered.Count + 3) / 4);
            summary.text = filtered.Count + " moves  ·  Page " + (page + 1) + " / " + pages;
            nextPage.interactable = pages > 1;
            detail.gameObject.SetActive(Selected != null);
            if (Selected == null) return;
            detailName.text = Selected.name;
            detailKind.text = Selected.kind == MoveKind.Punch ? "Punch · equip to A or B" : "Kick · equip to A or B";
            detailDuration.text = Selected.duration.ToString("0.00", CultureInfo.InvariantCulture) + " seconds";
            DrawPose(detailDrawing, Selected);
        }

        private void DrawPose(MoveEditorController.PoseDrawing drawing, MoveDefinition definition)
        {
            for (int i = 0; i < 12; i++) angles[i] = MoveEvaluator.Sample(definition, (JointId)i, definition.duration * .5f);
            MovePoseMath.Evaluate(angles, points); drawing.Draw(points);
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

        private static TextMeshProUGUI Text(Transform root, string text)
        {
            foreach (var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (label.name == "Text " + text) return label;
            throw new InvalidOperationException("Missing library label: " + text);
        }
    }
}
