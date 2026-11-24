using UnityEngine;

namespace StickFighter
{
    public sealed class UiIdleMotion : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 7f;
        [SerializeField] private float breathAmplitude = 0.035f;
        [SerializeField] private float speed = 3.0f;

        private RectTransform rect;
        private Vector2 basePosition;
        private Vector3 baseScale;
        private bool initialized;

        private void Awake()
        {
            CaptureBase();
        }

        private void OnEnable()
        {
            CaptureBase();
        }

        private void CaptureBase()
        {
            if (initialized) return;
            rect = GetComponent<RectTransform>();
            if (rect != null)
            {
                basePosition = rect.anchoredPosition;
                baseScale = rect.localScale;
                initialized = true;
            }
        }

        private void Update()
        {
            if (!initialized || rect == null) return;
            float phase = Time.unscaledTime * speed;
            float bob = Mathf.Sin(phase) * bobAmplitude;
            float breath = Mathf.Sin(phase) * breathAmplitude;

            rect.anchoredPosition = new Vector2(basePosition.x, basePosition.y + bob);
            rect.localScale = new Vector3(
                baseScale.x * (1f - breath * 0.5f),
                baseScale.y * (1f + breath),
                baseScale.z);
        }
    }
}
