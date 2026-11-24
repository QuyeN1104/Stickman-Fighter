using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter.UIReview.Editor
{
    public static class ShopScreen
    {
        private const string SpritesRoot = "Assets/StickFighter/Content/Sprites/UI/";

        private struct ShopItem
        {
            public string id, name, category, price, state, spritePath;
            public Color color;
            public bool selected;
            public ShopItem(string id, string n, string c, string p, string s, Color clr, string sp, bool sel = false)
            {
                this.id = id; name = n; category = c; price = p; state = s; color = clr; spritePath = sp; selected = sel;
            }
        }

        public static RectTransform Build()
        {
            var root = Ui.Root("Shop", Ui.Aqua);
            Ui.Header(root, "STICK SHOP", "Home");

            var coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Currency/icon-coin.png");

            // Attach and configure ShopSpriteLibrary for runtime sprite swapping
            var spriteLib = root.gameObject.AddComponent<ShopSpriteLibrary>();
            spriteLib.Configure(coinSprite, new[]
            {
                new ShopSpriteLibrary.Entry { id = "skin_navy", sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Skins/skin-classic-navy.png") },
                new ShopSpriteLibrary.Entry { id = "skin_cyan", sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Skins/skin-neon-cyan.png") },
                new ShopSpriteLibrary.Entry { id = "skin_crimson", sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Skins/skin-crimson-fury.png") },
                new ShopSpriteLibrary.Entry { id = "skin_ninja", sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Skins/skin-shadow-ninja.png") },
                new ShopSpriteLibrary.Entry { id = "skin_gold", sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Skins/skin-golden-master.png") },
                new ShopSpriteLibrary.Entry { id = "acc_headband", sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Accessories/acc-ninja-headband.png") },
                new ShopSpriteLibrary.Entry { id = "acc_gloves", sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Accessories/acc-boxing-gloves.png") },
                new ShopSpriteLibrary.Entry { id = "acc_belt", sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Accessories/acc-champion-belt.png") },
                new ShopSpriteLibrary.Entry { id = "move_uppercut", sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Moves/move-dragon-uppercut.png") },
                new ShopSpriteLibrary.Entry { id = "move_tornado", sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Moves/move-tornado-kick.png") },
                new ShopSpriteLibrary.Entry { id = "move_ironwall", sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Moves/move-iron-wall.png") },
            });

            // Coin Balance Widget with Production Coin Sprite
            var wallet = Ui.Panel(root, "WalletBadge", 1230f, 26f, 330f, 70f, Ui.White);
            if (coinSprite != null)
            {
                var coinIcon = Ui.Panel(wallet, "CoinIcon", 18f, 11f, 48f, 48f, Color.white, false);
                var coinImg = coinIcon.GetComponent<Image>();
                coinImg.sprite = coinSprite;
                coinImg.preserveAspect = true;
                var spinFrames = new Sprite[8];
                for (int f = 0; f < 8; f++)
                    spinFrames[f] = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + $"Currency/Spin/coin-spin-{f}.png");
                coinIcon.gameObject.AddComponent<UiSpriteAnimator>().Configure(coinImg, spinFrames, 12f);
                Ui.Text(wallet, "1,500", 76f, 0f, 240f, 70f, 28f, Ui.Navy, true, TextAlignmentOptions.MidlineLeft);
            }
            else
            {
                Ui.Text(wallet, "1,500", 10f, 0f, 310f, 70f, 28f, Ui.Navy, true, TextAlignmentOptions.Center);
            }

            // ==================== LEFT COLUMN: FITTING & PREVIEW BOOTH ====================
            var booth = Ui.Panel(root, "PreviewBooth", 64f, 114f, 480f, 746f, Ui.White);

            // Booth Header Tag
            Ui.Badge(booth, "FITTING BOOTH", 24f, 20f, 200f, Ui.Mist);

            // Arena Stage Backdrop
            var stage = Ui.Panel(booth, "StageBackdrop", 24f, 68f, 432f, 370f, Ui.Mist);
            Ui.Panel(stage, "StageFloor", 0f, 330f, 432f, 40f, Ui.Slate);
            Ui.Line(stage, new Vector2(30f, 330f), new Vector2(402f, 330f), 4f, Ui.Yellow);

            // Production Sprite Preview in Fitting Booth
            Color neonCyan = new Color(0.11f, 0.83f, 0.89f);
            var previewRect = Ui.Panel(stage, "PreviewImage", 86f, 24f, 260f, 290f, Color.white, false);
            var previewImg = previewRect.GetComponent<Image>();
            previewImg.sprite = spriteLib.GetSprite("skin_cyan");
            previewImg.preserveAspect = true;
            previewRect.gameObject.AddComponent<UiIdleMotion>();

            // Inspected Item Details
            Ui.Text(booth, "NEON CYAN SKIN", 24f, 456f, 432f, 44f, 32f, Ui.Navy, true);
            var tagBadge = Ui.Panel(booth, "RarityBadge", 24f, 508f, 240f, 36f, Ui.Yellow);
            Ui.Text(tagBadge, "SPECIAL PALETTE", 0f, 0f, 240f, 36f, 18f, Ui.Navy, true, TextAlignmentOptions.Center);

            Ui.Text(booth, "Vibrant neon body glow that electrified strikes and stands out in every arena match.",
                24f, 554f, 432f, 60f, 19f, Ui.Slate);

            // Hero Action Button
            var boothBtn = Ui.Button(booth, "BUY · 500", 24f, 642f, 432f, 80f, Ui.Yellow);
            boothBtn.gameObject.name = "BoothActionBtn";
            if (coinSprite != null)
            {
                var bCoin = Ui.Panel(boothBtn.transform, "BoothCoinIcon", 310f, 18f, 44f, 44f, Color.white, false);
                var bCoinImg = bCoin.GetComponent<Image>();
                bCoinImg.sprite = coinSprite;
                bCoinImg.preserveAspect = true;
            }

            // ==================== RIGHT COLUMN: CATEGORY TABS & CATALOG GRID ====================
            var catalog = Ui.Panel(root, "CatalogArea", 574f, 114f, 962f, 746f, Color.clear, false);

            // Category Filter Tabs
            Ui.Button(catalog, "SKINS", 0f, 0f, 280f, 56f, Ui.Yellow);
            Ui.Button(catalog, "ACCESSORIES", 296f, 0f, 300f, 56f, Ui.White);
            Ui.Button(catalog, "MOVE PACKS", 612f, 0f, 350f, 56f, Ui.White);
            Ui.Panel(catalog, "SkinsActiveIndicator", 0f, 56f, 280f, 5f, Ui.Navy);

            // Grid of Catalog Items (2 columns x 3 rows)
            ShopItem[] items =
            {
                new ShopItem("skin_navy", "CLASSIC NAVY", "DEFAULT SKIN", "OWNED", "EQUIPPED", Ui.Navy, "Skins/skin-classic-navy.png"),
                new ShopItem("skin_cyan", "NEON CYAN", "SPECIAL SKIN", "500 COINS", "INSPECTING", neonCyan, "Skins/skin-neon-cyan.png", true),
                new ShopItem("skin_crimson", "CRIMSON FURY", "SPECIAL SKIN", "500 COINS", "BUY", new Color(0.95f, 0.22f, 0.22f), "Skins/skin-crimson-fury.png"),
                new ShopItem("skin_ninja", "SHADOW NINJA", "STEALTH SKIN", "750 COINS", "BUY", new Color(0.12f, 0.14f, 0.18f), "Skins/skin-shadow-ninja.png"),
                new ShopItem("skin_gold", "GOLDEN MASTER", "CHAMPION SKIN", "1,000 COINS", "BUY", new Color(1.0f, 0.82f, 0.12f), "Skins/skin-golden-master.png"),
                new ShopItem("acc_headband", "NINJA HEADBAND", "HEAD ACCESSORY", "300 COINS", "BUY", Ui.Coral, "Accessories/acc-ninja-headband.png")
            };

            float itemW = 466f, itemH = 180f, gapX = 30f, gapY = 20f, startY = 82f;
            for (int i = 0; i < items.Length; i++)
            {
                float col = i % 2;
                float row = i / 2;
                float x = col * (itemW + gapX);
                float y = startY + row * (itemH + gapY);

                var outline = Ui.Panel(catalog, "ItemCardOutline_" + i, x, y, itemW, itemH,
                    items[i].selected ? Ui.Yellow : Ui.White);
                var card = Ui.Panel(outline, "CardInner", 6f, 6f, itemW - 12f, itemH - 12f, Ui.White);

                // Left preview swatch with real Sprite
                var swatch = Ui.Panel(card, "Swatch", 14f, 14f, 130f, 140f, Ui.Mist);
                var thumbRect = Ui.Panel(swatch, "SwatchImage", 8f, 8f, 114f, 124f, Color.white, false);
                var thumbImg = thumbRect.GetComponent<Image>();
                thumbImg.sprite = spriteLib.GetSprite(items[i].id);
                thumbImg.preserveAspect = true;

                // Info
                Ui.Text(card, items[i].name, 160f, 14f, 280f, 34f, 23f, Ui.Navy, true);
                Ui.Text(card, items[i].category, 160f, 48f, 280f, 26f, 17f, Ui.Slate);

                // Status or Price Button
                if (items[i].state == "EQUIPPED")
                {
                    var eqBadge = Ui.Panel(card, "EqBadge", 160f, 96f, 260f, 50f, Ui.Navy);
                    Ui.Text(eqBadge, "EQUIPPED", 0f, 0f, 260f, 50f, 20f, Ui.White, true, TextAlignmentOptions.Center);
                }
                else if (items[i].state == "INSPECTING")
                {
                    var inspBadge = Ui.Panel(card, "InspBadge", 160f, 96f, 260f, 50f, Ui.Yellow);
                    Ui.Text(inspBadge, "500 COINS · PREVIEW", 0f, 0f, 260f, 50f, 18f, Ui.Navy, true, TextAlignmentOptions.Center);
                }
                else
                {
                    Ui.Button(card, items[i].price, 160f, 96f, 260f, 50f, Ui.Mist);
                }
            }

            return root;
        }
    }
}
