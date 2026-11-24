using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter.UIReview.Editor
{
    public static class AchievementsScreen
    {
        private const string SpritesRoot = "Assets/StickFighter/Content/Sprites/UI/";

        private struct Feat
        {
            public string title, desc, progress, reward, status, pose;
            public float ratio;
            public Feat(string t, string d, string p, float r, string rew, string s, string po)
            {
                title = t; desc = d; progress = p; ratio = r; reward = rew; status = s; pose = po;
            }
        }

        private struct MatchEntry
        {
            public string result, mode, timeAgo, duration, hp, combo, coins;
            public Color color;
            public MatchEntry(string r, Color c, string m, string t, string d, string h, string cb, string cn)
            {
                result = r; color = c; mode = m; timeAgo = t; duration = d; hp = h; combo = cb; coins = cn;
            }
        }

        public static RectTransform Build()
        {
            var root = Ui.Root("Achievements", Ui.Aqua);
            Ui.Header(root, "ACHIEVEMENTS & HISTORY", "Home");

            // Coin Balance Widget with Production Animated Coin Sprite
            var wallet = Ui.Panel(root, "WalletBadge", 1230f, 26f, 330f, 70f, Ui.White);
            var coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Currency/icon-coin.png");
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

            // Main Mode Tabs: ACHIEVEMENTS & MATCH HISTORY
            Ui.Button(root, "ACHIEVEMENTS", 64f, 114f, 260f, 56f, Ui.Yellow);
            Ui.Button(root, "MATCH HISTORY", 334f, 114f, 260f, 56f, Ui.White);
            Ui.Panel(root, "TasksSelectedIndicator", 64f, 170f, 260f, 5f, Ui.Navy);

            // Total Progress Badge with animated Trophy Sprite (no cluttered subtitle)
            var trophySprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Achievements/icon-trophy.png");
            if (trophySprite != null)
            {
                var compBadge = Ui.Panel(root, "CompletionBadge", 1160f, 114f, 400f, 56f, Ui.White);
                var tIcon = Ui.Panel(compBadge, "TrophyIcon", 12f, 8f, 40f, 40f, Color.white, false);
                var tImg = tIcon.GetComponent<Image>();
                tImg.sprite = trophySprite;
                tImg.preserveAspect = true;
                tIcon.gameObject.AddComponent<UiIdleMotion>();
                var badgeTxt = Ui.Text(compBadge, "0 / 8 COMPLETED", 60f, 0f, 328f, 56f, 21f, Ui.Navy, true, TextAlignmentOptions.MidlineLeft);
                badgeTxt.gameObject.name = "CompletionText";
            }
            else
            {
                Ui.Badge(root, "0 / 8 COMPLETED", 1200f, 114f, 360f, Ui.White);
            }

            // ==================== CONTAINER 1: ACHIEVEMENTS LIST ====================
            var tasksContainer = Ui.Panel(root, "TasksContainer", 64f, 200f, 1472f, 670f, Color.clear, false);

            // Category Filter Buttons
            Ui.Button(tasksContainer, "ALL", 0f, 0f, 140f, 46f, Ui.White);
            Ui.Button(tasksContainer, "COMBAT", 150f, 0f, 170f, 46f, Ui.White);
            Ui.Button(tasksContainer, "CREATION", 330f, 0f, 180f, 46f, Ui.White);
            Ui.Button(tasksContainer, "TRAINING", 520f, 0f, 180f, 46f, Ui.White);
            Ui.Panel(tasksContainer, "FilterAllLine", 0f, 46f, 140f, 4f, Ui.Yellow);

            Feat[] feats =
            {
                new Feat("FIRST BLOOD", "Win your first battle against CPU", "0 / 1", 0f, "+100", "0/1", "punch"),
                new Feat("MOVE ARTISAN", "Create and save your first custom move", "0 / 1", 0f, "+100", "0/1", "punch"),
                new Feat("5-WIN STREAK", "Achieve a consecutive 5-win streak", "0 / 5", 0f, "+300", "0/5", "kick"),
                new Feat("IRON WALL", "Block 20 incoming attacks with Guard", "0 / 20", 0f, "+150", "0/20", "guard"),
                new Feat("COMBO MASTER", "Execute a 3-hit combo in a single exchange", "0 / 3", 0f, "+200", "0/3", "kick"),
                new Feat("FLAWLESS VICTORY", "Win a match without taking any damage", "0 / 1", 0f, "+250", "0/1", "guard"),
                new Feat("MOVE COLLECTOR", "Save 5 custom moves in your move library", "0 / 5", 0f, "+250", "0/5", "punch"),
                new Feat("TRAINING DEDICATION", "Practice in the Training Gym for 3 minutes", "0 / 180", 0f, "+100", "0/180", "guard")
            };

            float cardW = 720f, cardH = 132f, gapX = 32f, gapY = 16f, startY = 60f;
            for (int i = 0; i < feats.Length; i++)
            {
                float col = i % 2;
                float row = i / 2;
                float x = col * (cardW + gapX);
                float y = startY + row * (cardH + gapY);

                var card = Ui.Panel(tasksContainer, "Card_" + i, x, y, cardW, cardH, Ui.White);

                // Icon Box with themed production sprite
                var iconBox = Ui.Panel(card, "IconBox", 14f, 14f, 96f, 104f, Ui.Mist);
                string featSpritePath = feats[i].pose == "kick" ? SpritesRoot + "Moves/move-tornado-kick.png"
                    : feats[i].pose == "guard" ? SpritesRoot + "Moves/move-iron-wall.png"
                    : SpritesRoot + "Moves/move-dragon-uppercut.png";
                var featSprite = AssetDatabase.LoadAssetAtPath<Sprite>(featSpritePath);
                if (featSprite != null)
                {
                    var fIcon = Ui.Panel(iconBox, "FeatIcon", 10f, 14f, 76f, 76f, Color.white, false);
                    var fImg = fIcon.GetComponent<Image>();
                    fImg.sprite = featSprite;
                    fImg.preserveAspect = true;
                }
                else
                {
                    Ui.Stickman(iconBox, 8f, 6f, 0.32f, Ui.Navy, feats[i].pose);
                }

                // Title & Description (explicitly named for dynamic filtering)
                var titleTxt = Ui.Text(card, feats[i].title, 122f, 12f, 380f, 34f, 24f, Ui.Navy, true);
                titleTxt.gameObject.name = "TitleText";
                var descTxt = Ui.Text(card, feats[i].desc, 122f, 44f, 396f, 28f, 18f, Ui.Slate);
                descTxt.gameObject.name = "DescText";

                // Progress Bar
                var progBg = Ui.Panel(card, "ProgBg", 122f, 84f, 310f, 22f, Ui.Mist);
                var fill = Ui.Panel(progBg, "ProgFill", 0f, 0f, 0f, 22f, Ui.Teal);
                fill.sizeDelta = new Vector2(Mathf.Clamp01(feats[i].ratio) * 310f, 22f);

                var progTxt = Ui.Text(card, feats[i].progress, 440f, 80f, 92f, 28f, 18f, Ui.Navy, true);
                progTxt.gameObject.name = "ProgText";

                // Reward Pill with real Coin Sprite (zero missing unicode emojis)
                var rewardPill = Ui.Panel(card, "RewardPill", 544f, 12f, 154f, 36f, Ui.Mist);
                if (coinSprite != null)
                {
                    var rIcon = Ui.Panel(rewardPill, "CoinIcon", 12f, 5f, 26f, 26f, Color.white, false);
                    var rImg = rIcon.GetComponent<Image>();
                    rImg.sprite = coinSprite;
                    rImg.preserveAspect = true;
                    var rTxt = Ui.Text(rewardPill, feats[i].reward, 44f, 0f, 100f, 36f, 22f, Ui.Navy, true, TextAlignmentOptions.MidlineLeft);
                    rTxt.gameObject.name = "RewardText";
                }
                else
                {
                    var rTxt = Ui.Text(rewardPill, feats[i].reward + " COINS", 4f, 0f, 146f, 36f, 18f, Ui.Navy, true, TextAlignmentOptions.Center);
                    rTxt.gameObject.name = "RewardText";
                }

                // All 3 status controls created on every card so runtime state transitions always work
                var claimBtn = Ui.Button(card, "CLAIM", 544f, 56f, 154f, 60f, Ui.Yellow);
                claimBtn.gameObject.SetActive(feats[i].status == "CLAIM");

                var claimedBadge = Ui.Panel(card, "ClaimedBadge", 544f, 58f, 154f, 54f, Ui.Mist);
                Ui.Text(claimedBadge, "CLAIMED", 0f, 0f, 154f, 54f, 20f, Ui.Slate, true, TextAlignmentOptions.Center);
                claimedBadge.gameObject.SetActive(feats[i].status == "CLAIMED");

                var progBadge = Ui.Panel(card, "ProgBadge", 544f, 58f, 154f, 54f, Ui.Mist);
                Ui.Text(progBadge, feats[i].status, 0f, 0f, 154f, 54f, 20f, Ui.Teal, true, TextAlignmentOptions.Center);
                progBadge.gameObject.SetActive(feats[i].status != "CLAIM" && feats[i].status != "CLAIMED");
            }

            // ==================== CONTAINER 2: MATCH HISTORY (Initially inactive) ====================
            var historyContainer = Ui.Panel(root, "HistoryContainer", 64f, 222f, 1472f, 650f, Color.clear, false);
            historyContainer.gameObject.SetActive(false);

            // History Overall Stats Banner
            var banner = Ui.Panel(historyContainer, "StatsBanner", 0f, 0f, 1472f, 64f, Ui.Navy);
            var bannerText = Ui.Text(banner, "TOTAL MATCHES: 0    |    WINS: 0 (0% WIN RATE)    |    WIN STREAK: 0    |    COINS EARNED: +0",
                20f, 0f, 1432f, 64f, 22f, Ui.White, true, TextAlignmentOptions.Center);
            bannerText.gameObject.name = "StatsBannerText";

            var emptyPanel = Ui.Panel(historyContainer, "EmptyHistoryPanel", 286f, 180f, 900f, 220f, Ui.White);
            Ui.Text(emptyPanel, "NO MATCHES RECORDED YET", 40f, 44f, 820f, 52f, 34f, Ui.Navy, true, TextAlignmentOptions.Center);
            Ui.Text(emptyPanel, "Fight a match in VS COMPUTER mode to automatically record your battle stats and earn Coins.",
                60f, 108f, 780f, 68f, 22f, Ui.Slate, false, TextAlignmentOptions.Center);
            emptyPanel.gameObject.SetActive(false);

            MatchEntry[] matches =
            {
                new MatchEntry("VICTORY", Ui.Yellow, "VS COMPUTER", "10 minutes ago", "42s", "HP: 75%", "Max Combo: 4 Hits", "+100"),
                new MatchEntry("VICTORY", Ui.Yellow, "VS COMPUTER", "1 hour ago", "58s", "HP: 30%", "Max Combo: 6 Hits", "+150"),
                new MatchEntry("DEFEAT", Ui.Coral, "VS COMPUTER", "2 hours ago", "35s", "HP: 0%", "Max Combo: 2 Hits", "+20"),
                new MatchEntry("VICTORY", Ui.Yellow, "VS COMPUTER", "Yesterday", "26s", "HP: 100%", "Max Combo: 5 Hits", "+250"),
                new MatchEntry("DOUBLE KO", Ui.Slate, "VS COMPUTER", "Yesterday", "60s", "HP: 0%", "Max Combo: 4 Hits", "+50")
            };

            float hCardW = 1472f, hCardH = 100f, hGapY = 14f, hStartY = 80f;
            for (int j = 0; j < matches.Length; j++)
            {
                float hy = hStartY + j * (hCardH + hGapY);
                var hCard = Ui.Panel(historyContainer, "Match_" + j, 0f, hy, hCardW, hCardH, Ui.White);

                var rBadge = Ui.Panel(hCard, "ResBadge", 16f, 16f, 200f, 68f, matches[j].color);
                Ui.Text(rBadge, matches[j].result, 0f, 0f, 200f, 68f, 26f, Ui.Navy, true, TextAlignmentOptions.Center);

                var modeTxt = Ui.Text(hCard, matches[j].mode, 236f, 16f, 360f, 36f, 25f, Ui.Navy, true);
                modeTxt.gameObject.name = "ModeText";
                var timeTxt = Ui.Text(hCard, matches[j].timeAgo, 236f, 52f, 360f, 30f, 20f, Ui.Slate);
                timeTxt.gameObject.name = "TimeText";

                var statsTxt = Ui.Text(hCard, matches[j].duration + "   ·   " + matches[j].hp + "   ·   " + matches[j].combo,
                    600f, 32f, 590f, 36f, 24f, Ui.Navy);
                statsTxt.gameObject.name = "StatsDetails";

                // Coin Pill with real Coin Sprite
                var coinPill = Ui.Panel(hCard, "CoinPill", 1250f, 20f, 196f, 60f, Ui.Mist);
                if (coinSprite != null)
                {
                    var hCoinIcon = Ui.Panel(coinPill, "CoinIcon", 16f, 12f, 36f, 36f, Color.white, false);
                    var hCoinImg = hCoinIcon.GetComponent<Image>();
                    hCoinImg.sprite = coinSprite;
                    hCoinImg.preserveAspect = true;
                    var hCoinTxt = Ui.Text(coinPill, matches[j].coins, 62f, 0f, 124f, 60f, 26f, Ui.Navy, true, TextAlignmentOptions.MidlineLeft);
                    hCoinTxt.gameObject.name = "CoinText";
                }
                else
                {
                    var hCoinTxt = Ui.Text(coinPill, matches[j].coins + " COINS", 0f, 0f, 196f, 60f, 22f, Ui.Navy, true, TextAlignmentOptions.Center);
                    hCoinTxt.gameObject.name = "CoinText";
                }
            }

            return root;
        }
    }
}
