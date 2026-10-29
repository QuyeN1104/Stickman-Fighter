using UnityEngine;

namespace StickFighter.UIReview
{
    public sealed class UiReviewJointTarget : MonoBehaviour, ICanvasRaycastFilter
    {
        [SerializeField] private RectTransform[] handles;

        public void Configure(RectTransform[] jointTargets)
        {
            handles = jointTargets;
        }

        public bool IsRaycastLocationValid(Vector2 point, Camera eventCamera)
        {
            var target = (RectTransform)transform;
            Vector2 center = RectTransformUtility.WorldToScreenPoint(eventCamera, target.TransformPoint(target.rect.center));
            float distance = (point - center).sqrMagnitude;
            if (handles == null) return true;
            // Overlapping finger targets should select the nearest visible joint, not the last sibling.
            foreach (var other in handles)
            {
                if (other == null || other == target || !other.gameObject.activeInHierarchy) continue;
                Vector2 candidate = RectTransformUtility.WorldToScreenPoint(eventCamera, other.TransformPoint(other.rect.center));
                if ((point - candidate).sqrMagnitude < distance) return false;
            }
            return true;
        }
    }
}
