using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public sealed partial class StickmanController
{
    private void CreateCombatButtons()
    {
        punchCanvas = new GameObject("Punch Canvas", typeof(Canvas),
            typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        punchCanvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = punchCanvas.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        if (EventSystem.current == null)
        {
            punchEventSystem = new GameObject("Punch Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            punchEventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        CreateActionButton("Punch", "PUNCH [J]", -28f, Punch);
        CreateActionButton("Kick", "KICK [K]", -204f, Kick);
    }

    private void CreateActionButton(string name, string text, float x, UnityEngine.Events.UnityAction action)
    {
        var buttonObject = new GameObject(name + " Button", typeof(RectTransform),
            typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
        buttonObject.transform.SetParent(punchCanvas.transform, false);
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(x, 28f);
        rect.sizeDelta = new Vector2(160f, 64f);
        var image = buttonObject.GetComponent<UnityEngine.UI.Image>();
        image.color = new Color(0.10f, 0.12f, 0.15f);
        var button = buttonObject.GetComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
        button.onClick.AddListener(action);

        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        labelObject.transform.SetParent(rect, false);
        var labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        var label = labelObject.GetComponent<TMPro.TextMeshProUGUI>();
        label.font = TMPro.TMP_Settings.defaultFontAsset;
        label.text = text;
        label.fontSize = 26f;
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
    }
}
