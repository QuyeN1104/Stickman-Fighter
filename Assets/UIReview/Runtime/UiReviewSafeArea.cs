using System.Collections.Generic;
using UnityEngine;
using Screen = UnityEngine.Device.Screen;

namespace StickFighter.UIReview
{
    [RequireComponent(typeof(RectTransform))]
    [ExecuteAlways]
    [DefaultExecutionOrder(-100)]
    public sealed class UiReviewSafeArea : MonoBehaviour
    {
        [SerializeField] private RectTransform content;
        private RectTransform safeArea;
        private readonly List<UnityEngine.UI.Image> backgrounds = new List<UnityEngine.UI.Image>();
        private readonly List<UnityEngine.UI.Image> atmospheres = new List<UnityEngine.UI.Image>();
        private UnityEngine.UI.Image viewportBackground, viewportAtmosphere;
        private bool initialized;
        private Rect lastBounds;
        private Vector2 lastViewport, lastParentSize;
#if UNITY_EDITOR
        private readonly HashSet<Object> previewObjects = new HashSet<Object>();
        private readonly List<System.Action> previewRestores = new List<System.Action>();
        private readonly List<GameObject> previewGraphics = new List<GameObject>();
        private DrivenRectTransformTracker previewTracker;
        private bool restoringPreview;

        private void OnEnable()
        {
            Canvas.preWillRenderCanvases += RefreshPreview;
            UnityEditor.EditorApplication.delayCall += RequestPreviewRepaint;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += BeforeSave;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaved += AfterSave;
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayStateChanged;
        }

        private void OnDisable()
        {
            Canvas.preWillRenderCanvases -= RefreshPreview;
            UnityEditor.EditorApplication.delayCall -= RequestPreviewRepaint;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= BeforeSave;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaved -= AfterSave;
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayStateChanged;
            RestorePreview();
        }

        private void RefreshPreview()
        {
            if (this == null || !isActiveAndEnabled || restoringPreview || Application.IsPlaying(gameObject)
                || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode
                || UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(gameObject.scene)) return;
            ApplyLayout(Screen.safeArea, new Vector2(Screen.width, Screen.height));
        }

        private void RequestPreviewRepaint()
        {
            if (this == null || !isActiveAndEnabled || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode
                || UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(gameObject.scene)) return;
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        private void BeforeSave(UnityEngine.SceneManagement.Scene scene, string path)
        {
            if (scene == gameObject.scene) RestorePreview();
        }

        private void AfterSave(UnityEngine.SceneManagement.Scene scene)
        {
            if (scene == gameObject.scene) UnityEditor.EditorApplication.delayCall += RequestPreviewRepaint;
        }

        private void OnPlayStateChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingEditMode) RestorePreview();
        }

        private void RestorePreview()
        {
            if (previewObjects.Count == 0 && previewGraphics.Count == 0) return;
            restoringPreview = true;
            previewTracker.Clear();
            for (int i = previewRestores.Count - 1; i >= 0; i--) previewRestores[i]();
            foreach (var graphic in previewGraphics) if (graphic != null) DestroyImmediate(graphic);
            previewObjects.Clear(); previewRestores.Clear(); previewGraphics.Clear();
            backgrounds.Clear(); atmospheres.Clear(); initialized = false;
            restoringPreview = false;
        }
#endif

        private void Track(RectTransform rect)
        {
#if UNITY_EDITOR
            if (Application.IsPlaying(gameObject) || !previewObjects.Add(rect)) return;
            var min = rect.anchorMin; var max = rect.anchorMax; var pivot = rect.pivot;
            var position = rect.anchoredPosition; var size = rect.sizeDelta; var scale = rect.localScale;
            previewTracker.Add(this, rect, DrivenTransformProperties.All);
            previewRestores.Add(() =>
            {
                if (rect == null) return;
                rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot;
                rect.anchoredPosition = position; rect.sizeDelta = size; rect.localScale = scale;
            });
#endif
        }

        private void Track(UnityEngine.UI.Image image)
        {
#if UNITY_EDITOR
            if (Application.IsPlaying(gameObject) || !previewObjects.Add(image)) return;
            var enabled = image.enabled; var color = image.color; var sprite = image.sprite;
            previewRestores.Add(() => { if (image != null) { image.enabled = enabled; image.color = color; image.sprite = sprite; } });
#endif
        }

        private void TrackCreated(GameObject graphic)
        {
#if UNITY_EDITOR
            if (Application.IsPlaying(gameObject)) return;
            graphic.hideFlags = HideFlags.HideAndDontSave;
            previewGraphics.Add(graphic);
#endif
        }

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
            if (Application.IsPlaying(gameObject)) ApplyLayout(Screen.safeArea, new Vector2(Screen.width, Screen.height));
        }

        public void ApplyLayout(Rect bounds, Vector2 viewport)
        {
            if (content == null || viewport.x <= 0 || viewport.y <= 0 || bounds.width <= 0 || bounds.height <= 0) return;
            if (safeArea == null) safeArea = GetComponent<RectTransform>();
            var parent = safeArea.parent as RectTransform;
            if (parent == null || parent.rect.width <= 0 || parent.rect.height <= 0) return;
            // Simulator dimensions are settled during rendering, not between Editor updates.
            if (!initialized || bounds != lastBounds || viewport != lastViewport || parent.rect.size != lastParentSize)
            {
                Track(safeArea); Track(content);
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
                lastBounds = bounds; lastViewport = viewport; lastParentSize = parent.rect.size;
            }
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
                TrackCreated(backdrop.gameObject);
            }
            Track(backdrop);
            backdrop.anchorMin = Vector2.zero; backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            viewportBackground = backdrop.GetComponent<UnityEngine.UI.Image>();
            Track(viewportBackground);
            backdrop.gameObject.layer = canvas.gameObject.layer;
            viewportBackground.raycastTarget = false;
            var atmosphere = new GameObject("Viewport Atmosphere", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<RectTransform>();
            atmosphere.SetParent(backdrop, false);
            TrackCreated(atmosphere.gameObject);
            atmosphere.gameObject.layer = canvas.gameObject.layer;
            atmosphere.anchorMin = Vector2.zero; atmosphere.anchorMax = Vector2.one;
            atmosphere.offsetMin = atmosphere.offsetMax = Vector2.zero;
            viewportAtmosphere = atmosphere.GetComponent<UnityEngine.UI.Image>();
            viewportAtmosphere.raycastTarget = false;
            foreach (RectTransform screen in content)
            {
                if (screen.sizeDelta != new Vector2(1600, 900)) continue;
                Track(screen);
                RectTransform line = null;
                int endpoints = 0;
                foreach (RectTransform region in screen)
                {
                    Track(region);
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
                Track(background);
                background.enabled = false;
                if (image != null) { Track(image); image.enabled = false; }
            }
        }

        private static void AnchorRegion(RectTransform region)
        {
            // Runtime controls already have intentional anchors. Only convert the authored top-left layout.
            var authoredAnchor = new Vector2(0, 1);
            if (region.anchorMin != authoredAnchor || region.anchorMax != authoredAnchor) return;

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
