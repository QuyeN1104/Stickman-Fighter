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
            var root = Ui.Root("Home", Ui.Aqua);

            var firstLine = Ui.Text(root, "STICK", 76f, 48f, 830f, 138f, 110f, Ui.Navy, true);
            firstLine.textWrappingMode = TextWrappingModes.NoWrap;
            var secondLine = Ui.Text(root, "FIGHTER", 76f, 166f, 830f, 138f, 110f, Ui.Navy, true);
            secondLine.textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Line(root, new Vector2(90f, 314f), new Vector2(652f, 286f), 15f, Ui.Yellow);
            Ui.Panel(root, "Tagline", 90f, 326f, 438f, 48f, Ui.White);
            Ui.Text(root, "Your moves. Your style.", 110f, 329f, 398f, 40f, 27f, Ui.Navy, true,
                TextAlignmentOptions.Center);

            var ghost = Ui.Teal;
            ghost.a = 0.23f;
            Ui.Stickman(root, 178f, 404f, 0.97f, ghost, "guard");
            Ui.Stickman(root, 302f, 376f, 1.08f, ghost, "ready");
            Ui.Stickman(root, 470f, 346f, 1.23f, Ui.Navy, "kick");
            Ui.Line(root, new Vector2(660f, 432f), new Vector2(805f, 399f), 13f, Ui.Yellow);
            Ui.Line(root, new Vector2(790f, 422f), new Vector2(838f, 471f), 13f, Ui.Yellow);
            Ui.Line(root, new Vector2(839f, 471f), new Vector2(807f, 527f), 13f, Ui.Yellow);
            Ui.Line(root, new Vector2(740f, 359f), new Vector2(777f, 315f), 16f, Ui.Coral);
            Ui.Line(root, new Vector2(799f, 370f), new Vector2(826f, 351f), 13f, Ui.Yellow);

            MenuButton(root, "FIGHT", 104f, 148f, Ui.Yellow, "FightModes", "fight");
            MenuButton(root, "CREATE A MOVE", 274f, 118f, Ui.White, "Templates", "create");
            MenuButton(root, "CUSTOMIZE", 414f, 118f, Ui.White, "Library", "moves");
            MenuButton(root, "TRAINING", 554f, 118f, Ui.Navy, "Training", "target");

            var resume = Ui.Button(root, "", 64f, 772f, 600f, 92f, Ui.White, "SimpleEditor");
            Ui.Stickman(resume.transform, 18f, 7f, 0.22f, Ui.Navy, "punch");
            Ui.Text(resume.transform, "Continue editing", 96f, 10f, 420f, 28f, 21f, Ui.Slate);
            Ui.Text(resume.transform, "Straight punch", 96f, 37f, 420f, 40f, 31f, Ui.Navy, true);
            Ui.Text(resume.transform, ">", 538f, 16f, 40f, 55f, 42f, Ui.Navy, true,
                TextAlignmentOptions.Center);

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
