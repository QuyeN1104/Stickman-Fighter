using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace StickFighter.UIReview.Editor
{
    public static class Ui
    {
        public static readonly Color Aqua = Hex("1BD4E3");
        public static readonly Color Teal = Hex("087F9B");
        public static readonly Color Navy = Hex("061D49");
        public static readonly Color Yellow = Hex("FFE83B");
        public static readonly Color Coral = Hex("FF6B57");
        public static readonly Color White = Color.white;
        public static readonly Color Mist = Hex("EAFBFC");
        public static readonly Color Slate = Hex("365872");
        public const string ArtPath = "Assets/UIReview/Art";
        private static Sprite rounded, circle, gym;
        private static TMP_FontAsset bodyFont, displayFont;

        public static void LoadExistingAssets()
        {
            rounded = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "/Rounded.png");
            circle = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "/Circle.png");
            gym = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "/Gym.png");
            bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ArtPath + "/DisplayFont.asset");
            if (rounded == null || circle == null || bodyFont == null || displayFont == null)
                throw new System.InvalidOperationException("Existing UI art and fonts are required.");
        }

        public static void PrepareAssets()
        {
            Directory.CreateDirectory(ArtPath);
            MakeShape("Rounded", false);
            MakeShape("Circle", true);
            AssetDatabase.Refresh();
            rounded = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "/Rounded.png");
            circle = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "/Circle.png");
            string gymPath = ArtPath + "/Gym.png";
            if (File.Exists(gymPath))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(gymPath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            gym = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "/Gym.png");
            bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (bodyFont == null) throw new System.InvalidOperationException("The existing TMP body font is missing.");
            displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ArtPath + "/DisplayFont.asset");
            if (displayFont == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>(ArtPath + "/LilitaOne-Regular.ttf");
                if (source != null)
                {
                    displayFont = TMP_FontAsset.CreateFontAsset(source);
                    displayFont.name = "UI Review Display";
                    AssetDatabase.CreateAsset(displayFont, ArtPath + "/DisplayFont.asset");
                    if (displayFont.material != null) AssetDatabase.AddObjectToAsset(displayFont.material, displayFont);
                    foreach (var atlas in displayFont.atlasTextures)
                        if (atlas != null && !AssetDatabase.Contains(atlas)) AssetDatabase.AddObjectToAsset(atlas, displayFont);
                }
            }
            if (displayFont == null) displayFont = bodyFont;
            AssetDatabase.SaveAssets();
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }

        private static void MakeShape(string name, bool isCircle)
        {
            string path = ArtPath + "/" + name + ".png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                var pixels = new Color[64 * 64];
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - Vector2.one * 32f;
                    float distance = isCircle ? p.magnitude - 31f
                        : new Vector2(Mathf.Max(Mathf.Abs(p.x) - 16f, 0f), Mathf.Max(Mathf.Abs(p.y) - 16f, 0f)).magnitude - 15f;
                    pixels[y * 64 + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - distance));
                }
                texture.SetPixels(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = isCircle ? Vector4.zero : Vector4.one * 16f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        public static RectTransform Root(string id, Color background)
        {
            var root = Rect(null, id, 0, 0, 1600, 900);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;
            var image = root.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = background;
            image.raycastTarget = false;
            if (background == Aqua && gym != null)
            {
                image.sprite = gym;
                image.color = White;
                Panel(root, "Atmosphere", 0, 0, 1600, 900, new Color(Aqua.r, Aqua.g, Aqua.b, 0.32f), false);
            }
            return root;
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var result = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            result.gameObject.layer = 5;
            result.SetParent(parent, false);
            result.anchorMin = result.anchorMax = new Vector2(0, 1);
            result.pivot = new Vector2(0, 1);
            result.anchoredPosition = new Vector2(x, -y);
            result.sizeDelta = new Vector2(width, height);
            return result;
        }

        public static RectTransform Panel(Transform parent, string name, float x, float y, float width, float height, Color fill, bool rounded = true)
        {
            var rect = Rect(parent, name, x, y, width, height);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = fill;
            image.sprite = rounded ? Ui.rounded : null;
            image.type = rounded ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.raycastTarget = false;
            return rect;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float x, float y, float width, float height, float size, Color color, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var rect = Rect(parent, "Text " + text.Split('\n')[0], x, y, width, height);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = bold && size >= 27 ? displayFont : bodyFont;
            label.fontSize = size;
            label.fontStyle = bold && label.font == bodyFont ? FontStyles.Bold : FontStyles.Normal;
            label.text = text;
            label.color = color;
            label.alignment = align;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            return label;
        }

        public static UnityEngine.UI.Button Button(Transform parent, string label, float x, float y, float width, float height, Color fill, string destination = null)
        {
            Panel(parent, label + " Shadow", x, y + 5, width, height, new Color(Navy.r, Navy.g, Navy.b, 0.14f));
            var rect = Panel(parent, "Button " + label, x, y, width, height, fill);
            var image = rect.GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.94f, 0.98f, 1f);
            colors.pressedColor = new Color(0.77f, 0.87f, 0.92f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            var caption = Text(rect, label, 10, 0, width - 20, height, width < 180 ? 22 : 28,
                fill == Navy ? White : Navy, true, TextAlignmentOptions.Center);
            caption.font = displayFont;
            caption.fontStyle = FontStyles.Normal;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.rectTransform.anchorMin = Vector2.zero;
            caption.rectTransform.anchorMax = Vector2.one;
            caption.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            caption.rectTransform.offsetMin = new Vector2(8, 4);
            caption.rectTransform.offsetMax = new Vector2(-8, -4);
            if (!string.IsNullOrEmpty(destination))
                rect.gameObject.AddComponent<UiReviewLink>().Configure(destination);
            return button;
        }

        public static RectTransform Circle(Transform parent, float x, float y, float diameter, Color color)
        {
            var rect = Panel(parent, "Circle", x, y, diameter, diameter, color, false);
            rect.GetComponent<UnityEngine.UI.Image>().sprite = circle;
            return rect;
        }

        public static void Line(Transform parent, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 delta = b - a;
            var rect = Panel(parent, "Line", a.x, a.y, delta.magnitude, width, color, false);
            rect.pivot = new Vector2(0, 0.5f);
            rect.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            Circle(parent, a.x - width / 2, a.y - width / 2, width, color);
            Circle(parent, b.x - width / 2, b.y - width / 2, width, color);
        }

        public static RectTransform Stickman(Transform parent, float x, float y, float scale, Color color, string pose = "guard", bool facingRight = true)
        {
            var root = Rect(parent, "Stickman " + pose, facingRight ? x : x + 240 * scale, y, 240, 340);
            root.localScale = new Vector3(facingRight ? scale : -scale, scale, 1);
            Vector2 shoulder = new Vector2(114, 110), hip = new Vector2(104, 205);
            Line(root, shoulder, hip, 25, color);
            Limb(root, shoulder, new Vector2(73, 155), new Vector2(96, 173), color);
            Limb(root, shoulder, pose == "punch" ? new Vector2(180, 120) : new Vector2(156, 137),
                pose == "punch" ? new Vector2(224, 120) : new Vector2(184, 93), color);
            Limb(root, hip, new Vector2(73, 270), new Vector2(33, 326), color);
            Limb(root, hip, pose == "kick" ? new Vector2(178, 190) : new Vector2(158, 266),
                pose == "kick" ? new Vector2(228, 178) : new Vector2(202, 326), color);
            Circle(root, 79, 18, 76, color);
            Circle(root, 133, 41, 11, new Color(1, 1, 1, color.a));
            return root;
        }

        private static void Limb(Transform parent, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            Line(parent, a, b, 20, color);
            Line(parent, b, c, 20, color);
            Color joint = new Color(0.3f, 0.63f, 0.72f, color.a * 0.55f);
            Circle(parent, b.x - 8, b.y - 8, 16, joint);
        }

        public static void Header(Transform parent, string title, string backDestination = "Home")
        {
            var backBtn = Button(parent, "", 40, 28, 104, 68, White, backDestination);
            backBtn.gameObject.name = "Button < Back";
            var backSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/StickFighter/Content/Sprites/UI/Icons/icon-back.png");
            if (backSprite != null)
            {
                var bIcon = Panel(backBtn.transform, "BackIcon", 24, 10, 56, 48, Color.white, false);
                var bImg = bIcon.GetComponent<UnityEngine.UI.Image>();
                bImg.sprite = backSprite;
                bImg.preserveAspect = true;
            }
            else
            {
                Text(backBtn.transform, "<", 0, 0, 104, 68, 34, Navy, true, TextAlignmentOptions.Center);
            }
            var background = parent.GetComponent<UnityEngine.UI.Image>();
            if (background != null && background.sprite == gym && gym != null)
                Panel(parent, "Title Surface", 162, 25, Mathf.Min(1100, title.Length * 31f + 40), 80, White);
            Text(parent, title, 174, 25, 1100, 80, 48, Navy, true);
        }

        public static void Badge(Transform parent, string text, float x, float y, float width, Color fill)
        {
            var panel = Panel(parent, "Badge " + text, x, y, width, 40, fill);
            Text(panel, text, 8, 0, width - 16, 40, width < 150 ? 16 : 20, fill == Navy ? White : Navy, true, TextAlignmentOptions.Center);
        }

        public static UnityEngine.UI.Slider Slider(Transform parent, string label, float x, float y, float width, float value)
        {
            Text(parent, label, x, y, width - 100, 38, 26, Navy, true);
            var number = Text(parent, Mathf.RoundToInt(value * 100) + "%", x + width - 100, y, 100, 38, 24, Navy, true, TextAlignmentOptions.MidlineRight);
            var root = Panel(parent, "Slider " + label, x, y + 40, width, 48, Color.clear, false);
            root.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var slider = root.gameObject.AddComponent<UnityEngine.UI.Slider>();
            Panel(root, "Track", 24, 17, width - 48, 14, new Color(Teal.r, Teal.g, Teal.b, 0.16f));
            var fillArea = Rect(root, "Fill Area", 24, 17, width - 48, 14);
            var fill = Panel(fillArea, "Fill", 0, 0, 0, 14, Yellow);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            fill.pivot = new Vector2(0, 0.5f);
            var handleArea = Rect(root, "Handle Area", 24, 0, width - 48, 48);
            var handle = Circle(handleArea, 0, 0, 48, Navy);
            handle.pivot = new Vector2(0.5f, 0.5f);
            handle.sizeDelta = new Vector2(48, 0);
            var image = handle.GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget = true;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = image;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.value = value;
            root.gameObject.AddComponent<UiReviewSliderValue>().Configure(number);
            return slider;
        }

        public static UnityEngine.UI.Toggle Toggle(Transform parent, string label, float x, float y, float width, bool value)
        {
            var root = Panel(parent, "Toggle " + label, x, y, width, 60, Mist);
            root.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            Text(root, label, 16, 0, width - 100, 60, 25, Navy, true);
            var box = Circle(root, width - 64, 8, 44, White);
            var image = box.GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget = true;
            var mark = Circle(box, 8, 8, 28, Teal);
            var toggle = root.gameObject.AddComponent<UnityEngine.UI.Toggle>();
            toggle.targetGraphic = image;
            toggle.graphic = mark.GetComponent<UnityEngine.UI.Image>();
            toggle.isOn = value;
            return toggle;
        }
    }
}
