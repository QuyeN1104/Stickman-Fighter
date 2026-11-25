using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed class CustomizeGearController : MonoBehaviour
    {
        private readonly List<ShopItemDefinition> owned = new List<ShopItemDefinition>();
        private readonly Button[] cards = new Button[5], tabs = new Button[2], gearTabs = new Button[2];
        private readonly Image[] icons = new Image[5];
        private readonly TextMeshProUGUI[] captions = new TextMeshProUGUI[5];
        private ShopManager shop;
        private ShopSpriteLibrary sprites;
        private MoveLibraryController library;
        private RectTransform appearance, figure;
        private TextMeshProUGUI count, previewName, previewState;
        private Image baseFigure, headband, belt, leftGlove, rightGlove;
        private Button equip, flipButton;
        private Action<string> feedback;
        private string category = "Skin", selectedId;
        private bool gearShown, flipped;

        public void Initialize(MoveLibraryController moveLibrary, ShopManager manager, ShopSpriteLibrary artwork, Action<string> onFeedback)
        {
            library = moveLibrary;
            shop = manager;
            sprites = artwork;
            feedback = onFeedback;
            var root = library.Workspace;
            tabs[0] = ButtonAt(root, "Moves & loadout", "MOVES & LOADOUT", 0, 0, 285, 60, () => Show(false));
            tabs[1] = ButtonAt(root, "Appearance", "APPEARANCE", 299, 0, 235, 60, () => Show(true));
            appearance = GameplayUi.Rect(root, "Appearance content", 0, 82, 1472, 666);
            var collection = Panel(appearance, "Owned gear", 0, 0, 854, 666, Color.white);
            var preview = Panel(appearance, "Fighter preview", 874, 0, 598, 666, Color.white);
            Text(collection, "Gear title", "OWNED GEAR", 24, 20, 430, 52, 33);
            count = Text(collection, "Owned count", "", 630, 20, 200, 52, 23);
            count.alignment = TextAlignmentOptions.MidlineRight;
            gearTabs[0] = ButtonAt(collection, "Skins", "SKINS", 24, 90, 152, 52, () => SelectCategory("Skin"));
            gearTabs[1] = ButtonAt(collection, "Accessories", "ACCESSORIES", 190, 90, 204, 52, () => SelectCategory("Accessory"));
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cards[i] = ButtonAt(collection, "Owned item " + i, "", 24 + i % 2 * 408, 164 + i / 2 * 155, 394, 139, () =>
                {
                    if (index >= owned.Count) return;
                    selectedId = owned[index].id;
                    Refresh();
                    feedback?.Invoke("select");
                });
                icons[i] = MakeImage(cards[i].transform, "Icon", 12, 16, 90, 107);
                captions[i] = Text(cards[i].transform, "Gear label", "", 112, 16, 260, 107, 24);
                captions[i].textWrappingMode = TextWrappingModes.Normal;
            }
            Text(preview, "Preview heading", "FIGHTER PREVIEW", 24, 20, 360, 52, 33);
            flipButton = ButtonAt(preview, "Flip fighter", "FACE LEFT", 418, 22, 156, 52, () =>
            {
                flipped = !flipped;
                DrawPreview();
            });
            var stage = Panel(preview, "Fitting stage", 24, 90, 550, 430, GameplayUi.Mist);
            figure = GameplayUi.Rect(stage, "Fighter artwork", 0, 0, 390, 390);
            figure.anchorMin = figure.anchorMax = figure.pivot = Vector2.one * .5f;
            figure.anchoredPosition = Vector2.zero;
            baseFigure = MakeImage(figure, "Skin sprite", 0, 0, 390, 390);
            headband = Accessory("Headband", .485f, .14f, 113, sprites?.GetWornAccessorySprite("acc_headband"));
            belt = Accessory("Belt", .45f, .53f, 78, sprites?.GetWornAccessorySprite("acc_belt"));
            var glove = Resources.Load<Sprite>("CustomizeGlove");
            leftGlove = Accessory("Left glove", .47f, .37f, 44, glove);
            leftGlove.rectTransform.localRotation = Quaternion.Euler(0, 0, -24);
            rightGlove = Accessory("Right glove", .76f, .32f, 44, glove);
            previewName = Text(preview, "Preview name", "", 24, 530, 350, 37, 29);
            previewState = Text(preview, "Preview state", "", 24, 575, 350, 42, 21);
            equip = ButtonAt(preview, "Equip", "EQUIP", 404, 550, 170, 58, EquipSelected);
            Show(false);
        }

        public void Refresh()
        {
            if (!gearShown) return;
            owned.Clear();
            foreach (var item in shop.GetCatalog())
                if (item.category == category && shop.IsOwned(item.id)) owned.Add(item);
            if (!owned.Exists(item => item.id == selectedId))
                selectedId = owned.Count > 0 ? owned[0].id : null;
            count.text = $"{owned.Count} OWNED";
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].gameObject.SetActive(i < owned.Count);
                if (i >= owned.Count) continue;
                var item = owned[i];
                cards[i].GetComponent<Image>().color = item.id == selectedId ? GameplayUi.Yellow : GameplayUi.Mist;
                icons[i].sprite = sprites?.GetSprite(item.id);
                icons[i].enabled = icons[i].sprite != null;
                string state = IsEquipped(item.id) ? "EQUIPPED" : item.typeTag;
                captions[i].text = item.name + "\n" + state;
            }
            DrawPreview();
        }

        public void ShowMoves() => Show(false);

        private void Show(bool appearanceSelected)
        {
            gearShown = appearanceSelected;
            library.SetVisible(!gearShown);
            appearance.gameObject.SetActive(gearShown);
            Tint(tabs[0], !gearShown);
            Tint(tabs[1], gearShown);
            if (gearShown) SelectCategory(category);
        }

        private void SelectCategory(string value)
        {
            category = value;
            selectedId = category == "Skin" ? shop.EquippedSkinId : shop.EquippedAccessoryId;
            Tint(gearTabs[0], value == "Skin");
            Tint(gearTabs[1], value == "Accessory");
            Refresh();
        }

        private void EquipSelected()
        {
            if (string.IsNullOrEmpty(selectedId) || !shop.IsOwned(selectedId)) return;
            shop.Equip(selectedId);
            feedback?.Invoke("equip");
        }

        private void DrawPreview()
        {
            var item = owned.Find(entry => entry.id == selectedId);
            string skin = category == "Skin" && item != null ? item.id : shop.EquippedSkinId;
            string accessory = category == "Accessory" && item != null ? item.id : shop.EquippedAccessoryId;
            baseFigure.sprite = sprites?.GetSprite(skin);
            baseFigure.enabled = baseFigure.sprite != null;
            headband.enabled = accessory == "acc_headband" && headband.sprite != null;
            belt.enabled = accessory == "acc_belt" && belt.sprite != null;
            leftGlove.enabled = rightGlove.enabled = accessory == "acc_gloves" && leftGlove.sprite != null;
            figure.localScale = new Vector3(flipped ? -1 : 1, 1, 1);
            flipButton.GetComponentInChildren<TextMeshProUGUI>().text = flipped ? "FACE RIGHT" : "FACE LEFT";
            bool equipped = item != null && IsEquipped(item.id);
            previewName.text = item?.name ?? (category == "Skin" ? "NO OWNED SKINS" : "NO OWNED ACCESSORIES");
            previewState.text = item == null ? "" : equipped ? "EQUIPPED" : "PREVIEW";
            equip.gameObject.SetActive(item != null && !equipped);
        }

        private bool IsEquipped(string id) => shop.EquippedSkinId == id || shop.EquippedAccessoryId == id;
        private static void Tint(Button button, bool selected) => button.GetComponent<Image>().color = selected ? GameplayUi.Yellow : Color.white;

        private Image Accessory(string name, float x, float y, float size, Sprite sprite)
        {
            var image = MakeImage(figure, name, 0, 0, size, size);
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(x, 1 - y);
            rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = Vector2.zero;
            image.sprite = sprite;
            return image;
        }

        private RectTransform Panel(Transform parent, string name, float x, float y, float width, float height, Color color)
            => GameplayUi.Panel(parent, name, x, y, width, height, color, library.Shape);

        private TextMeshProUGUI Text(Transform parent, string name, string value, float x, float y, float w, float h, float size)
        {
            var label = GameplayUi.Text(parent, name, value, x, y, w, h, library.Font, size);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
        }

        private Button ButtonAt(Transform parent, string name, string value, float x, float y, float w, float h, Action click)
        {
            var button = GameplayUi.Button(parent, name, value, x, y, w, h, library.Font, GameplayUi.Mist, library.Shape);
            button.onClick.AddListener(() => click());
            return button;
        }

        private static Image MakeImage(Transform parent, string name, float x, float y, float w, float h)
        {
            var image = GameplayUi.Panel(parent, name, x, y, w, h, Color.white).GetComponent<Image>();
            image.preserveAspect = true;
            return image;
        }
    }
}
