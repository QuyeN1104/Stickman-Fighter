using UnityEngine;

namespace StickFighter.UIReview
{
    [RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class UiReviewLink : MonoBehaviour
    {
        [SerializeField] private string destination;
        private UnityEngine.UI.Button button;
        public string Destination => destination;

        public void Configure(string target)
        {
            destination = target;
        }

        private void Awake()
        {
            if (GetComponentInParent<OfflineGameController>(true) != null) return;
            button = GetComponent<UnityEngine.UI.Button>();
            button.onClick.AddListener(Open);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(Open);
        }

        private void Open()
        {
            var controller = FindFirstObjectByType<UiReviewController>();
            if (controller != null) controller.Navigate(destination);
        }
    }
}
