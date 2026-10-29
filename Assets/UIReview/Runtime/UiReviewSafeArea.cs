using UnityEngine;

namespace StickFighter.UIReview
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class UiReviewSafeArea : MonoBehaviour
    {
        [SerializeField] private RectTransform content;
        private RectTransform safeArea;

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
            if (content == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect bounds = Screen.safeArea;
            safeArea.anchorMin = new Vector2(bounds.xMin / Screen.width, bounds.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(bounds.xMax / Screen.width, bounds.yMax / Screen.height);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            float scale = Mathf.Min(safeArea.rect.width / 1600f, safeArea.rect.height / 900f);
            content.localScale = Vector3.one * scale;
        }
    }
}
