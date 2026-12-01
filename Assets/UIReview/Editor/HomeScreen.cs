using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter.UIReview.Editor
{
    public static class HomeScreen
    {
        private const string SpritesRoot = "Assets/StickFighter/Content/Sprites/UI/";

        public static RectTransform Build()
        {
            var root = Ui.Root("Home", Color.clear);
            root.GetComponent<Image>().color = Ui.Aqua;
            var gymTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Ui.ArtPath + "/Gym.png");
            if (gymTexture != null)
            {
                // Keep the Home artwork inside the prefab so it also renders in Prefab Mode.
                var gym = new GameObject("Gym Background", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                gym.gameObject.layer = root.gameObject.layer;
                gym.rectTransform.SetParent(root, false);
                gym.rectTransform.anchorMin = Vector2.zero;
                gym.rectTransform.anchorMax = Vector2.one;
                gym.rectTransform.offsetMin = gym.rectTransform.offsetMax = Vector2.zero;
                gym.texture = gymTexture;
                gym.raycastTarget = false;
            }

            var tint = Ui.Aqua;
            tint.a = 0.32f;
            var gymTint = Ui.Panel(root, "Gym Tint", 0, 0, 1600, 900, tint, false);
            gymTint.anchorMin = Vector2.zero;
            gymTint.anchorMax = Vector2.one;
            gymTint.offsetMin = gymTint.offsetMax = Vector2.zero;

            var firstLine = Ui.Text(root, "STICK", 76f, 48f, 830f, 138f, 110f, Ui.Navy, true);
            firstLine.textWrappingMode = TextWrappingModes.NoWrap;
            var secondLine = Ui.Text(root, "FIGHTER", 76f, 166f, 830f, 138f, 110f, Ui.Navy, true);
            secondLine.textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Line(root, new Vector2(90f, 314f), new Vector2(652f, 286f), 15f, Ui.Yellow);
            Ui.Panel(root, "Tagline", 90f, 326f, 438f, 48f, Ui.White);
            Ui.Text(root, "Your moves. Your style.", 110f, 329f, 398f, 40f, 27f, Ui.Navy, true,
                TextAlignmentOptions.Center);

            Ui.Stickman(root, 300f, 366f, 1.23f, Ui.Navy, "kick");

            MenuButton(root, "FIGHT", 104f, 148f, Ui.Yellow, "FightModes", "fight");
            MenuButton(root, "CREATE A MOVE", 274f, 118f, Ui.White, "Templates", "create");
            MenuButton(root, "CUSTOMIZE", 414f, 118f, Ui.White, "Library", "moves");
            MenuButton(root, "TRAINING", 554f, 118f, Ui.Navy, "Training", "target");

            // Live Coin Wallet Pill above FIGHT menu
            var coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Currency/icon-coin.png");
            var trophySprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Achievements/icon-trophy.png");
            var wallet = Ui.Panel(root, "WalletBadge", 1266f, 24f, 270f, 60f, Ui.White);
            if (coinSprite != null)
            {
                var cIcon = Ui.Panel(wallet, "CoinIcon", 14f, 8f, 44f, 44f, Color.white, false);
                var cImg = cIcon.GetComponent<Image>();
                cImg.sprite = coinSprite;
                cImg.preserveAspect = true;
                var spinFrames = new Sprite[8];
                for (int f = 0; f < 8; f++)
                    spinFrames[f] = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + $"Currency/Spin/coin-spin-{f}.png");
                cIcon.gameObject.AddComponent<UiSpriteAnimator>().Configure(cImg, spinFrames, 12f);
                var wTxt = Ui.Text(wallet, "1,500", 68f, 0f, 186f, 60f, 28f, Ui.Navy, true, TextAlignmentOptions.MidlineLeft);
                wTxt.gameObject.name = "WalletText";
            }
            else
            {
                var wTxt = Ui.Text(wallet, "1,500", 10f, 0f, 250f, 60f, 28f, Ui.Navy, true, TextAlignmentOptions.Center);
                wTxt.gameObject.name = "WalletText";
            }

            var shopBtn = Ui.Button(root, "SHOP", 690f, 780f, 320f, 76f, Ui.Yellow, "Shop");
            if (coinSprite != null)
            {
                var sIcon = Ui.Panel(shopBtn.transform, "ShopIcon", 22f, 14f, 48f, 48f, Color.white, false);
                var sImg = sIcon.GetComponent<Image>();
                sImg.sprite = coinSprite;
                sImg.preserveAspect = true;
                var sLabel = shopBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (sLabel != null) { sLabel.rectTransform.offsetMin = new Vector2(64f, 4f); }
            }

            var achBtn = Ui.Button(root, "ACHIEVEMENTS", 1030f, 780f, 360f, 76f, Ui.White, "Achievements");
            if (trophySprite != null)
            {
                var aIcon = Ui.Panel(achBtn.transform, "AchIcon", 18f, 15f, 46f, 46f, Color.white, false);
                var aImg = aIcon.GetComponent<Image>();
                aImg.sprite = trophySprite;
                aImg.preserveAspect = true;
                var aLabel = achBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (aLabel != null) { aLabel.rectTransform.offsetMin = new Vector2(62f, 4f); aLabel.fontSize = 24f; }
            }

            var settingsSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Icons/icon-settings.png");
            var settingsBtn = Ui.Button(root, settingsSprite != null ? "" : "SETTINGS", 1416f, 780f, 120f, 76f, Ui.White, "Settings");
            settingsBtn.gameObject.name = "Button SETTINGS";
            if (settingsSprite != null)
            {
                var gIcon = Ui.Panel(settingsBtn.transform, "SettingsIcon", 34f, 12f, 52f, 52f, Color.white, false);
                var gImg = gIcon.GetComponent<Image>();
                gImg.sprite = settingsSprite;
                gImg.preserveAspect = true;
            }
            return root;
        }

        private static void MenuButton(RectTransform root, string label, float y, float height,
            Color fill, string destination, string icon)
        {
            var button = Ui.Button(root, "", 1038f, y, 498f, height, fill, destination);
            var ink = fill == Ui.Navy ? Ui.White : Ui.Navy;
            Ui.Text(button.transform, label, 120f, 0f, 324f, height, label == "FIGHT" ? 48f : 33f,
                ink, true, TextAlignmentOptions.MidlineLeft);
            Ui.Text(button.transform, ">", 440f, 0f, 44f, height, 42f, ink, true,
                TextAlignmentOptions.Center);

            float centerY = height * 0.5f;
            if (icon == "fight")
            {
                Ui.Stickman(button.transform, 18f, centerY - 41f, 0.24f, ink, "guard");
                Ui.Stickman(button.transform, 63f, centerY - 41f, 0.24f, Ui.Coral, "guard", false);
            }
            else if (icon == "create")
            {
                Ui.Stickman(button.transform, 28f, centerY - 43f, 0.26f, ink, "punch");
            }
            else if (icon == "moves")
            {
                Ui.Panel(button.transform, "BackCard", 24f, centerY - 34f, 58f, 70f, Ui.Mist);
                Ui.Panel(button.transform, "FrontCard", 42f, centerY - 40f, 58f, 70f, Ui.Navy);
                Ui.Stickman(button.transform, 46f, centerY - 36f, 0.18f, Ui.White, "punch");
            }
            else
            {
                Ui.Circle(button.transform, 30f, centerY - 36f, 72f, Ui.White);
                Ui.Circle(button.transform, 39f, centerY - 27f, 54f, Ui.Coral);
                Ui.Circle(button.transform, 52f, centerY - 14f, 28f, Ui.Navy);
            }
        }
    }
}
