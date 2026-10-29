using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace StickFighter.UIReview
{
    public sealed class UiReviewController : MonoBehaviour
    {
        [SerializeField] private GameObject[] screens;
        [SerializeField] private TextMeshProUGUI toast;
        private readonly Stack<string> history = new Stack<string>();
        private string current = "Home";
        private float toastUntil;

        public void Configure(GameObject[] screenObjects, TextMeshProUGUI toastLabel)
        {
            screens = screenObjects;
            toast = toastLabel;
        }

        private void Awake()
        {
            Display();
        }

        public void Navigate(string destination)
        {
            if (destination == "Equipped" || destination == "ResetPreview")
            {
                toast.text = destination == "Equipped"
                    ? "Loadout preview only — no move was saved or equipped."
                    : "Reset preview only — no simulation is running.";
                toast.transform.parent.gameObject.SetActive(true);
                toast.transform.parent.SetAsLastSibling();
                toastUntil = Time.unscaledTime + 3f;
                return;
            }
            if (destination == "Back")
            {
                current = history.Count > 0 ? history.Pop() : "Home";
            }
            else
            {
                bool found = false;
                foreach (var screen in screens)
                    found |= screen != null && screen.name == destination;
                if (!found || destination == current)
                    return;
                if (destination == "Home")
                    history.Clear();
                else
                    history.Push(current);
                current = destination;
            }
            Display();
        }

        private void Display()
        {
            string background = "Home";
            if (IsOverlay(current))
            {
                foreach (string previous in history)
                {
                    if (!IsOverlay(previous))
                    {
                        background = previous;
                        break;
                    }
                }
            }
            foreach (var screen in screens)
            {
                if (screen == null) continue;
                bool visible = screen.name == current || IsOverlay(current) && screen.name == background;
                screen.SetActive(visible);
                if (visible && screen.name == current)
                    screen.transform.SetAsLastSibling();
            }
            if (toast != null) toast.transform.parent.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (toast != null && toast.transform.parent.gameObject.activeSelf && Time.unscaledTime >= toastUntil)
                toast.transform.parent.gameObject.SetActive(false);
        }

        private static bool IsOverlay(string id)
        {
            return id == "Pause" || id == "Results" || id == "SaveDialog"
                || id == "UnsavedDialog" || id == "Unavailable" || id == "Ready"
                || id == "Defeat" || id == "SaveError";
        }
    }
}
