using TMPro;
using UnityEngine;

namespace StickFighter.UIReview
{
    [RequireComponent(typeof(UnityEngine.UI.Slider))]
    public sealed class UiReviewSliderValue : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI label;
        private UnityEngine.UI.Slider slider;

        public void Configure(TextMeshProUGUI valueLabel)
        {
            label = valueLabel;
        }

        private void Awake()
        {
            slider = GetComponent<UnityEngine.UI.Slider>();
            slider.onValueChanged.AddListener(Refresh);
            Refresh(slider.value);
        }

        private void OnDestroy()
        {
            if (slider != null) slider.onValueChanged.RemoveListener(Refresh);
        }

        private void Refresh(float value)
        {
            if (label != null) label.text = Mathf.RoundToInt(value * 100f) + "%";
        }
    }
}
