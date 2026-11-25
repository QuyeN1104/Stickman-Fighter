using System;
using TMPro;
using UnityEngine;

namespace StickFighter
{
    public sealed class MoveSavePanel : MonoBehaviour
    {
        private RectTransform blocker;
        private TMP_InputField nameInput;
        private TextMeshProUGUI heading, error;

        public bool IsOpen => blocker != null && blocker.gameObject.activeSelf;
        public string MoveName => nameInput.text.Trim();

        public void Initialize(Transform parent, TMP_InputField inputTemplate, Sprite shape, Action confirm)
        {
            var font = inputTemplate.textComponent.font;
            blocker = GameplayUi.Panel(parent, "Save move overlay", 0, 0, 1600, 900, new Color(.02f, .08f, .2f, .73f));
            blocker.anchorMin = Vector2.zero;
            blocker.anchorMax = Vector2.one;
            blocker.offsetMin = blocker.offsetMax = Vector2.zero;
            blocker.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            var body = GameplayUi.Panel(blocker, "Save move dialog", 0, 0, 640, 302, GameplayUi.Mist, shape);
            body.anchorMin = body.anchorMax = body.pivot = Vector2.one * .5f;
            body.anchoredPosition = Vector2.zero;
            heading = GameplayUi.Text(body, "Heading", "SAVE NEW MOVE", 36, 22, 568, 45, font, 34);
            heading.alignment = TextAlignmentOptions.MidlineLeft;
            var nameLabel = GameplayUi.Text(body, "Name label", "MOVE NAME", 36, 78, 568, 28, font, 21);
            nameLabel.alignment = TextAlignmentOptions.MidlineLeft;

            nameInput = Instantiate(inputTemplate.gameObject, body, false).GetComponent<TMP_InputField>();
            nameInput.name = "Move name";
            nameInput.GetComponent<UnityEngine.UI.Image>().color = Color.white;
            var nameRect = (RectTransform)nameInput.transform;
            nameRect.anchorMin = nameRect.anchorMax = nameRect.pivot = new Vector2(0, 1);
            nameRect.anchoredPosition = new Vector2(36, -112);
            nameRect.sizeDelta = new Vector2(568, 62);
            var textRect = nameInput.textComponent.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(16, 6);
            textRect.offsetMax = new Vector2(-16, -6);
            nameInput.characterLimit = 32;

            error = GameplayUi.Text(body, "Save error", "", 36, 180, 568, 40, font, 19);
            error.alignment = TextAlignmentOptions.MidlineLeft;
            error.color = new Color32(153, 31, 45, 255);
            GameplayUi.Button(body, "Close save", "CANCEL", 284, 228, 142, 52, font, Color.white, shape).onClick.AddListener(Close);
            GameplayUi.Button(body, "Confirm save", "SAVE", 438, 228, 166, 52, font, GameplayUi.Yellow, shape)
                .onClick.AddListener(() => confirm());
            Close();
        }

        public void Open(MoveDefinition move, bool updating = false)
        {
            heading.text = updating ? "SAVE CHANGES" : "SAVE NEW MOVE";
            nameInput.text = move.name;
            error.text = "";
            blocker.gameObject.SetActive(true);
            blocker.SetAsLastSibling();
            nameInput.ActivateInputField();
        }

        public void Close()
        {
            if (blocker != null) blocker.gameObject.SetActive(false);
        }

        public void Error(string message) => error.text = message;
    }
}
