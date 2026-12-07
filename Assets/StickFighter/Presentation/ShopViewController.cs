using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed class ShopViewController : MonoBehaviour
    {
        private Transform root;
        private ShopManager shopManager;
        private CurrencyWallet wallet;
        private Action<string> onFeedback;

        private TextMeshProUGUI walletLabel;
        private TextMeshProUGUI boothName;
        private TextMeshProUGUI boothTag;
        private TextMeshProUGUI boothDesc;
        private Button boothActionBtn;
        private TextMeshProUGUI boothActionText;
        private Transform stageBackdrop;
        private ShopSpriteLibrary spriteLibrary;

        private string currentSelectedId = "skin_cyan";
        private string activeCategory = "Skin";

        public event Action<string> MovePackPurchased;

        public void Initialize(Transform screenRoot, ShopManager shop,
            CurrencyWallet currencyWallet, Action<string> feedbackCallback)
        {
            root = screenRoot;
            shopManager = shop;
            wallet = currencyWallet;
            onFeedback = feedbackCallback;
            spriteLibrary = root.GetComponent<ShopSpriteLibrary>();

            walletLabel = root.Find("WalletBadge")?.GetComponentInChildren<TextMeshProUGUI>();

            var booth = root.Find("PreviewBooth");
            if (booth != null)
            {
                boothName = booth.Find("Text NEON CYAN SKIN")?.GetComponent<TextMeshProUGUI>();
                if (boothName == null) boothName = booth.Find("BoothName")?.GetComponent<TextMeshProUGUI>();

                var tagPill = booth.Find("RarityBadge");
                boothTag = tagPill?.GetComponentInChildren<TextMeshProUGUI>();

                boothDesc = booth.Find("Text Vibrant neon body glow that electrified strikes and stands out in every arena match.")?.GetComponent<TextMeshProUGUI>();
                if (boothDesc == null) boothDesc = booth.Find("BoothDesc")?.GetComponent<TextMeshProUGUI>();

                boothActionBtn = booth.Find("Button BUY · 500 COINS")?.GetComponent<Button>();
                if (boothActionBtn == null) boothActionBtn = booth.Find("BoothActionBtn")?.GetComponent<Button>();
                if (boothActionBtn != null)
                {
                    boothActionText = boothActionBtn.GetComponentInChildren<TextMeshProUGUI>();
                    boothActionBtn.onClick.AddListener(OnBoothActionClicked);
                }

                stageBackdrop = booth.Find("StageBackdrop");
            }

            var catalog = root.Find("CatalogArea");
            if (catalog != null)
            {
                var skinsTab = catalog.Find("Button SKINS")?.GetComponent<Button>();
                var accTab = catalog.Find("Button ACCESSORIES")?.GetComponent<Button>();
                var moveTab = catalog.Find("Button MOVE PACKS")?.GetComponent<Button>();
                var indicator = catalog.Find("SkinsActiveIndicator")?.GetComponent<RectTransform>();

                if (skinsTab != null) skinsTab.onClick.AddListener(() => SwitchCategory("Skin", 0f, indicator));
                if (accTab != null) accTab.onClick.AddListener(() => SwitchCategory("Accessory", 296f, indicator));
                if (moveTab != null) moveTab.onClick.AddListener(() => SwitchCategory("MovePack", 612f, indicator));
            }

            BindCatalogItemCards();
            Refresh();
        }

        private void SwitchCategory(string category, float indicatorX, RectTransform indicator)
        {
            activeCategory = category;
            var filtered = GetFilteredItems();
            if (filtered.Count > 0 && FindItem(currentSelectedId)?.category != category)
                currentSelectedId = filtered[0].id;
            onFeedback?.Invoke("select");
            if (indicator != null) indicator.anchoredPosition = new Vector2(indicatorX, -56f);
            Refresh();
        }

        public void Refresh()
        {
            if (walletLabel != null && wallet != null)
                walletLabel.text = $"{wallet.Coins:N0}";

            RefreshBooth();
            RefreshCatalogCards();
        }

        private void BindCatalogItemCards()
        {
            var catalog = root.Find("CatalogArea");
            if (catalog == null || shopManager == null) return;
            for (int i = 0; i < 6; i++)
            {
                var cardOutline = catalog.Find("ItemCardOutline_" + i);
                if (cardOutline == null) continue;
                var cardInner = cardOutline.Find("CardInner");
                var clickBtn = cardInner != null ? cardInner.GetComponent<Button>() : null;
                if (clickBtn == null && cardInner != null)
                {
                    clickBtn = cardInner.gameObject.AddComponent<Button>();
                }
                int index = i;
                if (clickBtn != null)
                {
                    var hitArea = cardInner.GetComponent<Image>();
                    if (hitArea != null) hitArea.raycastTarget = true;
                    clickBtn.targetGraphic = hitArea;
                    foreach (var badge in cardInner.GetComponentsInChildren<Button>(true))
                    {
                        if (badge != clickBtn) badge.enabled = false;
                    }
                    clickBtn.onClick.RemoveAllListeners();
                    clickBtn.onClick.AddListener(() =>
                    {
                        var filtered = GetFilteredItems();
                        if (index < filtered.Count)
                        {
                            currentSelectedId = filtered[index].id;
                            onFeedback?.Invoke("select");
                            Refresh();
                        }
                    });
                }
            }
        }

        private List<ShopItemDefinition> GetFilteredItems()
        {
            var list = new List<ShopItemDefinition>();
            if (shopManager == null) return list;
            foreach (var item in shopManager.GetCatalog())
            {
                if (item.category == activeCategory) list.Add(item);
            }
            return list;
        }

        private void RefreshBooth()
        {
            if (shopManager == null) return;
            var item = FindItem(currentSelectedId) ?? shopManager.GetCatalog()[0];

            if (boothName != null) boothName.text = item.name;
            if (boothTag != null) boothTag.text = item.typeTag;
            if (boothDesc != null) boothDesc.text = item.description;

            // Update preview sprite in Fitting Booth
            if (stageBackdrop != null)
            {
                var previewImg = stageBackdrop.Find("PreviewImage")?.GetComponent<Image>();
                if (previewImg != null && spriteLibrary != null)
                {
                    var sprite = spriteLibrary.GetSprite(item.id);
                    if (sprite != null)
                    {
                        previewImg.sprite = sprite;
                        previewImg.color = Color.white;
                    }
                }
            }

            if (boothActionBtn != null && boothActionText != null)
            {
                bool isOwned = shopManager.IsOwned(item.id);
                bool isEquipped = shopManager.EquippedSkinId == item.id || shopManager.EquippedAccessoryId == item.id;
                var boothCoin = boothActionBtn.transform.Find("BoothCoinIcon")?.gameObject;

                if (isEquipped)
                {
                    boothActionBtn.interactable = false;
                    boothActionText.text = "EQUIPPED";
                    if (boothCoin != null) boothCoin.SetActive(false);
                }
                else if (isOwned)
                {
                    bool canEquip = item.category != "MovePack";
                    boothActionBtn.interactable = canEquip;
                    boothActionText.text = canEquip ? "EQUIP" : "OWNED";
                    if (boothCoin != null) boothCoin.SetActive(false);
                }
                else
                {
                    boothActionBtn.interactable = true;
                    boothActionText.text = $"BUY · {item.price:N0}";
                    if (boothCoin != null) boothCoin.SetActive(true);
                }
            }
        }

        private void RefreshCatalogCards()
        {
            var catalog = root.Find("CatalogArea");
            if (catalog == null || shopManager == null) return;
            var filtered = GetFilteredItems();

            for (int i = 0; i < 6; i++)
            {
                var cardOutline = catalog.Find("ItemCardOutline_" + i);
                if (cardOutline == null) continue;
                if (i < filtered.Count)
                {
                    cardOutline.gameObject.SetActive(true);
                    var item = filtered[i];
                    bool isSelected = item.id == currentSelectedId;
                    bool isOwned = shopManager.IsOwned(item.id);
                    bool isEquipped = shopManager.EquippedSkinId == item.id || shopManager.EquippedAccessoryId == item.id;

                    var outlineImg = cardOutline.GetComponent<Image>();
                    if (outlineImg != null)
                        outlineImg.color = isSelected ? new Color(1f, .91f, .23f) : Color.white;

                    var cardInner = cardOutline.Find("CardInner");
                    if (cardInner != null)
                    {
                        TextMeshProUGUI title = null, typeText = null;
                        foreach (Transform child in cardInner)
                        {
                            if (!child.name.StartsWith("Text ", StringComparison.Ordinal)) continue;
                            if (title == null) title = child.GetComponent<TextMeshProUGUI>();
                            else if (typeText == null) { typeText = child.GetComponent<TextMeshProUGUI>(); break; }
                        }
                        if (title != null) title.text = item.name;
                        if (typeText != null) typeText.text = item.typeTag;

                        // Swatch production sprite
                        var swatch = cardInner.Find("Swatch");
                        if (swatch != null)
                        {
                            var swatchImg = swatch.Find("SwatchImage")?.GetComponent<Image>();
                            if (swatchImg != null && spriteLibrary != null)
                            {
                                var sprite = spriteLibrary.GetSprite(item.id);
                                if (sprite != null)
                                {
                                    swatchImg.sprite = sprite;
                                    swatchImg.color = Color.white;
                                }
                            }
                        }

                        RefreshCardStatus(cardInner, item.price, isOwned, isEquipped);
                    }
                }
                else
                {
                    cardOutline.gameObject.SetActive(false);
                }
            }
        }

        private static void RefreshCardStatus(Transform card, int price, bool isOwned, bool isEquipped)
        {
            // Each slot has one authored status graphic and is reused across categories.
            foreach (Transform child in card)
            {
                if (child.name != "EqBadge" && child.name != "InspBadge" &&
                    !child.name.StartsWith("Button ", StringComparison.Ordinal)) continue;

                var label = child.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label == null) return;

                label.text = isEquipped ? "OWNED · EQUIPPED" : isOwned ? "OWNED" : $"{price:N0} COINS";
                label.fontSize = 18f;
                label.color = isEquipped ? Color.white : GameplayUi.Navy;

                var background = child.GetComponent<Image>();
                if (background != null)
                    background.color = isEquipped ? GameplayUi.Navy : isOwned ? GameplayUi.Yellow : GameplayUi.Mist;

                child.gameObject.SetActive(true);
                return;
            }
        }

        private void OnBoothActionClicked()
        {
            var item = FindItem(currentSelectedId);
            if (item == null || shopManager == null) return;

            if (shopManager.IsOwned(item.id))
            {
                shopManager.Equip(item.id);
                onFeedback?.Invoke("select");
            }
            else
            {
                if (shopManager.TryPurchase(item.id, wallet))
                {
                    onFeedback?.Invoke("equip");
                    if (item.category == "MovePack") MovePackPurchased?.Invoke(item.id);
                }
                else
                {
                    onFeedback?.Invoke("error");
                }
            }
            Refresh();
            var catalog = root.Find("CatalogArea");
            var index = GetFilteredItems().FindIndex(candidate => candidate.id == currentSelectedId);
            var selectedCard = index >= 0 ? catalog?.Find($"ItemCardOutline_{index}/CardInner")?.GetComponent<Button>() : null;
            GameplayUi.EnsureMenuFocus(root.gameObject, selectedCard);
        }

        private ShopItemDefinition FindItem(string id)
        {
            if (shopManager == null) return null;
            foreach (var item in shopManager.GetCatalog())
                if (item.id == id) return item;
            return null;
        }
    }
}
