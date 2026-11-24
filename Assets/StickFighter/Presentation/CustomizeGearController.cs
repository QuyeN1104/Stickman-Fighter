using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed class CustomizeGearController : MonoBehaviour
    {
        private Transform root;
        private ShopManager shopManager;
        private ShopSpriteLibrary spriteLibrary;
        private Action<string> onFeedback;
        private Action<string> onNavigate;
        private Action onGearChanged;

        private GameObject gearContainer;
        private GameObject galleryObj;
        private GameObject detailObj;
        private RectTransform tabIndicator;
        private readonly List<GameObject> moveFilterObjs = new List<GameObject>();

        private string activeTab = "Moves"; // "Moves", "Skin", "Accessory"

        public void Initialize(Transform libraryRoot, ShopManager shop, ShopSpriteLibrary sprites,
            Action<string> feedbackCallback, Action<string> navigateCallback, Action gearChangedCallback)
        {
            root = libraryRoot;
            shopManager = shop;
            spriteLibrary = sprites;
            onFeedback = feedbackCallback;
            onNavigate = navigateCallback;
            onGearChanged = gearChangedCallback;

            gearContainer = root.Find("GearTabContainer")?.gameObject;
            galleryObj = root.Find("Gallery")?.gameObject;
            tabIndicator = root.Find("CustomizeTabIndicator")?.GetComponent<RectTransform>();

            foreach (Transform child in root)
            {
                if (child.name.EndsWith("Details", StringComparison.Ordinal) && child.gameObject.activeSelf)
                {
                    detailObj = child.gameObject;
                    break;
                }
            }

            foreach (string name in new[] { "Button ALL", "Button PUNCHES", "Button KICKS", "Button GUARD", "AllSelected", "PunchesSelected", "KicksSelected", "Button + CREATE" })
            {
                var found = root.Find(name);
                if (found != null) moveFilterObjs.Add(found.gameObject);
            }

            var btnMoves = root.Find("Button TAB_MOVES")?.GetComponent<Button>();
            var btnSkins = root.Find("Button TAB_SKINS")?.GetComponent<Button>();
            var btnAcc = root.Find("Button TAB_ACCESSORIES")?.GetComponent<Button>();

            if (btnMoves != null) btnMoves.onClick.AddListener(() => SelectTab("Moves", 920f, 190f));
            if (btnSkins != null) btnSkins.onClick.AddListener(() => SelectTab("Skin", 1124f, 190f));
            if (btnAcc != null) btnAcc.onClick.AddListener(() => SelectTab("Accessory", 1328f, 208f));

            SelectTab("Moves", 920f, 190f, silent: true);
        }

        public void Refresh()
        {
            if (activeTab == "Moves") return;
            RefreshGearCards();
        }

        private void SelectTab(string tab, float indX, float indW, bool silent = false)
        {
            activeTab = tab;
            if (!silent) onFeedback?.Invoke("select");

            if (tabIndicator != null)
            {
                tabIndicator.anchoredPosition = new Vector2(indX, -178f);
                tabIndicator.sizeDelta = new Vector2(indW, 5f);
            }

            bool showMoves = tab == "Moves";
            if (galleryObj != null) galleryObj.SetActive(showMoves);
            if (detailObj != null) detailObj.SetActive(showMoves);
            if (gearContainer != null) gearContainer.SetActive(!showMoves);

            foreach (var obj in moveFilterObjs)
            {
                if (obj != null) obj.SetActive(showMoves);
            }

            if (!showMoves) RefreshGearCards();
        }

        private void RefreshGearCards()
        {
            if (gearContainer == null || shopManager == null) return;

            var items = new List<ShopItemDefinition>();
            foreach (var item in shopManager.GetCatalog())
            {
                if (item.category == activeTab) items.Add(item);
            }

            for (int i = 0; i < 5; i++)
            {
                var cardOutline = gearContainer.transform.Find("GearCard_" + i);
                if (cardOutline == null) continue;

                if (i >= items.Count)
                {
                    cardOutline.gameObject.SetActive(false);
                    continue;
                }

                cardOutline.gameObject.SetActive(true);
                var item = items[i];
                bool isOwned = shopManager.IsOwned(item.id);
                bool isEquipped = shopManager.EquippedSkinId == item.id || shopManager.EquippedAccessoryId == item.id;

                var outlineImg = cardOutline.GetComponent<Image>();
                if (outlineImg != null)
                    outlineImg.color = isEquipped ? new Color(1f, .91f, .23f) : Color.white;

                var inner = cardOutline.Find("CardInner");
                if (inner == null) continue;

                var nameTxt = inner.Find("GearName")?.GetComponent<TextMeshProUGUI>();
                if (nameTxt != null) nameTxt.text = item.name;

                var tagTxt = inner.Find("GearTag")?.GetComponent<TextMeshProUGUI>();
                if (tagTxt != null) tagTxt.text = item.typeTag;

                var swatchImg = inner.Find("Swatch/SwatchImage")?.GetComponent<Image>();
                if (swatchImg != null && spriteLibrary != null)
                {
                    var sp = spriteLibrary.GetSprite(item.id);
                    if (sp != null) swatchImg.sprite = sp;
                }

                var btn = inner.Find("GearActionBtn")?.GetComponent<Button>();
                var btnImg = inner.Find("GearActionBtn")?.GetComponent<Image>();
                var btnTxt = btn != null ? btn.GetComponentInChildren<TextMeshProUGUI>() : null;

                if (btn != null && btnTxt != null)
                {
                    btn.onClick.RemoveAllListeners();
                    string itemId = item.id;
                    if (isEquipped)
                    {
                        btnTxt.text = "EQUIPPED";
                        if (btnImg != null) btnImg.color = new Color(.024f, .114f, .286f);
                        btnTxt.color = Color.white;
                    }
                    else if (isOwned)
                    {
                        btnTxt.text = "EQUIP";
                        if (btnImg != null) btnImg.color = new Color(1f, .91f, .23f);
                        btnTxt.color = new Color(.024f, .114f, .286f);
                        btn.onClick.AddListener(() =>
                        {
                            shopManager.Equip(itemId);
                            onFeedback?.Invoke("select");
                            onGearChanged?.Invoke();
                            RefreshGearCards();
                        });
                    }
                    else
                    {
                        btnTxt.text = "IN SHOP";
                        if (btnImg != null) btnImg.color = new Color(.918f, .984f, .988f);
                        btnTxt.color = new Color(.212f, .345f, .447f);
                        btn.onClick.AddListener(() => onNavigate?.Invoke("Shop"));
                    }
                }
            }
        }
    }
}
