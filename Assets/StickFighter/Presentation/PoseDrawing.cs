using UnityEngine;

namespace StickFighter
{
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
