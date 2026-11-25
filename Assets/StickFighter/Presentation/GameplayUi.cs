using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StickFighter
{
    internal static class GameplayUi
    {
        internal static readonly Color Navy = new Color32(6, 29, 73, 255);
        internal static readonly Color Teal = new Color32(8, 127, 155, 255);
        internal static readonly Color Mist = new Color32(234, 251, 252, 255);
        internal static readonly Color Yellow = new Color32(255, 213, 49, 255);
        internal static readonly Color HealthRed = new Color32(232, 60, 76, 255);
        internal static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = 5; rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h);
            return rect;
        }
        internal static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color color, Sprite shape = null)
        {
            var rect = Rect(parent, name, x, y, w, h);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color; image.sprite = shape; image.type = shape != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.raycastTarget = false; return rect;
        }
        internal static TextMeshProUGUI Text(Transform parent, string name, string value, float x, float y, float w, float h, TMP_FontAsset font, float size = 23)
        {
            var text = Rect(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font; text.text = value; text.richText = false; text.color = Navy; text.raycastTarget = false;
            text.fontSize = size; text.enableAutoSizing = true; text.fontSizeMin = 14; text.fontSizeMax = size;
            text.alignment = TextAlignmentOptions.Center; return text;
        }
        internal static UnityEngine.UI.Button Button(Transform parent, string name, string value, float x, float y, float w, float h,
            TMP_FontAsset font, Color color, Sprite shape = null)
        {
            var root = Panel(parent, name, x, y, w, h, color, shape);
            var image = root.GetComponent<UnityEngine.UI.Image>(); image.raycastTarget = true;
            var button = root.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            Text(root, "Label", value, 8, 0, w - 16, h, font).color = color == Navy ? Color.white : Navy;
            return button;
        }

        internal static void EnableMenuButtons(GameObject root)
        {
            foreach (var button in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                if (!button.enabled) continue;
                var navigation = button.navigation;
                navigation.mode = Navigation.Mode.Automatic;
                button.navigation = navigation;
                if (button.targetGraphic == null) continue;
                button.transition = Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.highlightedColor = new Color32(239, 251, 255, 255);
                colors.selectedColor = new Color32(148, 224, 255, 255);
                colors.pressedColor = new Color32(150, 185, 205, 255);
                colors.fadeDuration = .06f;
                button.colors = colors;
            }
        }

        internal static void EnsureMenuFocus(GameObject root, UnityEngine.UI.Button preferred = null)
        {
            var events = EventSystem.current;
            if (events == null || !root.activeInHierarchy) return;
            var current = events.currentSelectedGameObject;
            if (current != null && current.transform.IsChildOf(root.transform)
                && CanFocus(current.GetComponent<UnityEngine.UI.Button>())) return;
            if (!CanFocus(preferred))
            {
                foreach (var button in root.GetComponentsInChildren<UnityEngine.UI.Button>())
                {
                    if (!CanFocus(button)) continue;
                    preferred = button;
                    break;
                }
            }
            events.SetSelectedGameObject(CanFocus(preferred) ? preferred.gameObject : null);
        }

        private static bool CanFocus(UnityEngine.UI.Button button) => button != null && button.IsActive()
            && button.IsInteractable() && button.navigation.mode != Navigation.Mode.None;

        internal static void Bottom(RectTransform rect, Vector2 offset, Vector2 size, bool right = true)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(right ? 1 : .5f, 0);
            rect.pivot = new Vector2(right ? 1 : .5f, 0);
            rect.anchoredPosition = offset; rect.sizeDelta = size;
        }
    }
}
