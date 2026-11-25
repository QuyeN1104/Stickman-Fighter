using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter.UIReview
{
    public sealed partial class Round3UiReview
    {
        private void DrawFigure(RectTransform root, Color color, bool alert)
        {
            float total = proportions[0] + proportions[1] + proportions[2] + proportions[5] + .18f;
            float scale = Mathf.Min(155f, (root.rect.height - 55f) / total);
            float ground = root.sizeDelta.y - 10f, center = root.sizeDelta.x * .5f;
            float upper = proportions[0] * scale, lower = proportions[1] * scale, spread = proportions[7] * scale;
            float reach = (upper + lower) * .96f;
            Vector2 hip = new Vector2(center, ground - Mathf.Sqrt(reach * reach - spread * spread * .25f));
            Vector2 shoulder = hip + new Vector2(alert ? 6 : 0, -proportions[2] * scale);
            Vector2 head = shoulder + new Vector2(0, -(.13f + proportions[5] * .5f) * scale);
            float width = proportions[6] * scale;
            SetLine(root, "Torso", hip, shoulder, width * 1.2f, color);
            SetLine(root, "Neck", shoulder, head, width * .8f, color);
            SetCircle(root, "Head", head, proportions[5] * scale, color);
            SetCircle(root, "Eye", head + new Vector2(proportions[5] * scale * .2f, -3), 6, Color.white);
            for (int side = -1; side <= 1; side += 2)
            {
                string suffix = side < 0 ? "L" : "R";
                Vector2 start = hip + Vector2.right * side * 5;
                Vector2 contact = new Vector2(center + side * spread * .5f, ground);
                Vector2 delta = contact - start;
                float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(upper - lower) + .001f, upper + lower - .001f);
                Vector2 direction = delta.normalized;
                float along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
                Vector2 knee = start + direction * along + new Vector2(direction.y, -direction.x)
                    * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
                SetLine(root, "Thigh" + suffix, start, knee, width, color);
                SetLine(root, "Shin" + suffix, knee, contact, width, color);
                SetCircle(root, "Guide" + suffix, contact, guides ? 10 : 0, Yellow);
                Vector2 elbow = shoulder + new Vector2(side * .19f * scale, proportions[3] * scale * .82f);
                Vector2 hand = alert ? shoulder + new Vector2((side < 0 ? -.13f : .27f) * scale, -.18f * scale)
                    : elbow + new Vector2(.10f * scale, proportions[4] * scale * .85f);
                SetLine(root, "UpperArm" + suffix, shoulder, elbow, width, color);
                SetLine(root, "Forearm" + suffix, elbow, hand, width, color);
            }
        }

        private RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = 5; rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h); return rect;
        }
        private RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rect = Rect(parent, name, x, y, w, h);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = rounded; image.type = UnityEngine.UI.Image.Type.Sliced; image.color = color; image.raycastTarget = false; return rect;
        }
        private TextMeshProUGUI Label(Transform parent, string name, string text, float x, float y, float w, float h, float size, Color color, bool bold = false)
        {
            var label = Rect(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.text = text; label.fontSize = size; label.color = color;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal; label.raycastTarget = false; return label;
        }
        private UnityEngine.UI.Button Button(Transform parent, string name, string text, float x, float y, float w, float h, Color color)
        {
            var root = Panel(parent, name, x, y, w, h, color);
            var image = root.GetComponent<UnityEngine.UI.Image>(); image.raycastTarget = true;
            var button = root.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            var label = Label(root, "Label", text, 8, 0, w - 16, h, w < 90 ? 23 : 25, Navy, true);
            label.alignment = TextAlignmentOptions.Center;
            return button;
        }
        private void Slider(Transform parent, string name, string text, float x, float y, float w, float min, float max, float value)
        {
            var root = Panel(parent, name, x, y, w, 66, Mist);
            root.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var slider = root.gameObject.AddComponent<UnityEngine.UI.Slider>();
            Label(root, "Title", text, 5, 0, w - 120, 32, 22, Navy);
            Label(root, "Value", value.ToString("0.00"), w - 100, 0, 100, 32, 22, Navy, true);
            Panel(root, "Track", 15, 44, w - 30, 8, Aqua);
            var area = Rect(root, "HandleArea", 15, 30, w - 30, 34);
            var handle = Panel(area, "Handle", 0, 0, 28, 34, Navy);
            handle.pivot = new Vector2(.5f, .5f);
            handle.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
            slider.minValue = min; slider.maxValue = max; slider.value = value;
        }
        private void SetLine(RectTransform root, string name, Vector2 a, Vector2 b, float width, Color color)
        {
            var rect = root.Find(name) as RectTransform ?? Panel(root, name, 0, 0, 1, 1, color);
            Vector2 delta = b - a;
            rect.pivot = new Vector2(0, .5f); rect.anchoredPosition = new Vector2(a.x, -a.y);
            rect.sizeDelta = new Vector2(delta.magnitude, width);
            rect.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }
        private void SetCircle(RectTransform root, string name, Vector2 center, float diameter, Color color)
        {
            var rect = root.Find(name) as RectTransform ?? Panel(root, name, 0, 0, 1, 1, color);
            rect.GetComponent<UnityEngine.UI.Image>().sprite = circle;
            rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = new Vector2(center.x, -center.y);
            rect.sizeDelta = Vector2.one * diameter; rect.gameObject.SetActive(diameter > 0);
        }
    }
}
