using System.Collections.Generic;
using UnityEngine;

namespace StickFighter.UIReview
{
    [RequireComponent(typeof(RectTransform))]
    [DefaultExecutionOrder(-100)]
    public sealed class UiReviewSafeArea : MonoBehaviour
    {
        [SerializeField] private RectTransform content;
        private RectTransform safeArea;
        private readonly List<UnityEngine.UI.Image> backgrounds = new List<UnityEngine.UI.Image>();
        private readonly List<UnityEngine.UI.Image> atmospheres = new List<UnityEngine.UI.Image>();
        private UnityEngine.UI.Image viewportBackground, viewportAtmosphere;
        private bool initialized;

        public void Configure(RectTransform designContent)
        {
            content = designContent;
        }

        private void Awake()
        {
            safeArea = GetComponent<RectTransform>();
        }

        private void LateUpdate()
        {
            ApplyLayout(Screen.safeArea, new Vector2(Screen.width, Screen.height));
        }

        public void ApplyLayout(Rect bounds, Vector2 viewport)
        {
            if (content == null || viewport.x <= 0 || viewport.y <= 0) return;
            if (safeArea == null) safeArea = GetComponent<RectTransform>();
            safeArea.anchorMin = new Vector2(bounds.xMin / viewport.x, bounds.yMin / viewport.y);
            safeArea.anchorMax = new Vector2(bounds.xMax / viewport.x, bounds.yMax / viewport.y);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            float scale = Mathf.Min(safeArea.rect.width / 1600f, safeArea.rect.height / 900f);
            if (scale <= 0) return;
            if (!initialized) InitializeLayout();
            content.anchorMin = content.anchorMax = content.pivot = Vector2.one * .5f;
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = safeArea.rect.size / scale;
            content.localScale = Vector3.one * scale;
            for (int i = 0; i < backgrounds.Count; i++)
            {
                var background = backgrounds[i];
                if (!background.gameObject.activeInHierarchy) continue;
                viewportBackground.sprite = background.sprite;
                viewportBackground.color = background.color;
                viewportAtmosphere.color = atmospheres[i] != null ? atmospheres[i].color : Color.clear;
                break;
            }
        }

        private void InitializeLayout()
        {
            initialized = true;
            var canvas = GetComponentInParent<Canvas>();
            var backdrop = canvas.transform.Find("Viewport Background") as RectTransform;
            if (backdrop == null)
            {
                backdrop = new GameObject("Viewport Background", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<RectTransform>();
                backdrop.SetParent(canvas.transform, false);
                backdrop.SetAsFirstSibling();
            }
            backdrop.anchorMin = Vector2.zero; backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            viewportBackground = backdrop.GetComponent<UnityEngine.UI.Image>();
            backdrop.gameObject.layer = canvas.gameObject.layer;
            viewportBackground.raycastTarget = false;
            var atmosphere = new GameObject("Viewport Atmosphere", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<RectTransform>();
            atmosphere.SetParent(backdrop, false);
            atmosphere.gameObject.layer = canvas.gameObject.layer;
            atmosphere.anchorMin = Vector2.zero; atmosphere.anchorMax = Vector2.one;
            atmosphere.offsetMin = atmosphere.offsetMax = Vector2.zero;
            viewportAtmosphere = atmosphere.GetComponent<UnityEngine.UI.Image>();
            viewportAtmosphere.raycastTarget = false;
            foreach (RectTransform screen in content)
            {
                if (screen.sizeDelta != new Vector2(1600, 900)) continue;
                RectTransform line = null;
                int endpoints = 0;
                foreach (RectTransform region in screen)
                {
                    AnchorRegion(region);
                    if (region.name == "Line") { line = region; endpoints = 2; }
                    else if (region.name == "Circle" && endpoints > 0)
                    {
                        region.anchoredPosition += Vector2.Scale(region.anchorMin - line.anchorMin, new Vector2(1600, 900));
                        region.anchorMin = region.anchorMax = line.anchorMin;
                        endpoints--;
                    }
                    else endpoints = 0;
                }
                screen.anchorMin = Vector2.zero; screen.anchorMax = Vector2.one;
                screen.offsetMin = screen.offsetMax = Vector2.zero;
                var background = screen.GetComponent<UnityEngine.UI.Image>();
                if (background == null || background.color.a < .99f) continue;
                var tint = screen.Find("Atmosphere");
                var image = tint != null ? tint.GetComponent<UnityEngine.UI.Image>() : null;
                backgrounds.Add(background); atmospheres.Add(image);
                background.enabled = false;
                if (image != null) image.enabled = false;
            }
        }

        private static void AnchorRegion(RectTransform region)
        {
            Vector2 size = region.rect.size;
            Vector2 center = region.anchoredPosition + Vector2.Scale(new Vector2(.5f, .5f) - region.pivot, size);
            float x = center.x < 600 ? 0 : center.x > 1000 ? 1 : .5f;
            float y = center.y > -300 ? 1 : center.y < -600 ? 0 : .5f;
            if (region.parent.name == "Home") y = center.y > -700 ? .5f : 0;
            region.anchorMin = region.anchorMax = new Vector2(x, y);
            region.anchoredPosition -= new Vector2(1600 * x, 900 * (y - 1));
            if (size.x >= 1440)
            {
                region.anchorMin = new Vector2(0, region.anchorMin.y);
                region.anchorMax = new Vector2(1, region.anchorMax.y);
                region.sizeDelta = new Vector2(size.x - 1600, region.sizeDelta.y);
                region.anchoredPosition = new Vector2(region.anchoredPosition.x + 1600 * x - 1600 * region.pivot.x, region.anchoredPosition.y);
            }
            if (region.name == "Physical Arena")
            {
                region.anchorMin = new Vector2(0, 0);
                region.anchorMax = Vector2.one;
                region.offsetMin = new Vector2(0, 258);
                region.offsetMax = new Vector2(0, -210);
            }
        }
    }
}
