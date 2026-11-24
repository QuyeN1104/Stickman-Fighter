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

            // Coin Balance Widget with Production Coin Sprite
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
                Ui.Text(wallet, "1,500 COINS", 76f, 0f, 240f, 70f, 26f, Ui.Navy, true, TextAlignmentOptions.MidlineLeft);
            }
            else
            {
                Ui.Text(wallet, "1,500 COINS", 10f, 0f, 310f, 70f, 26f, Ui.Navy, true, TextAlignmentOptions.Center);
            }

            // Main Mode Tabs: ACHIEVEMENTS & MATCH HISTORY
            var tasksTab = Ui.Button(root, "ACHIEVEMENTS", 64f, 114f, 260f, 56f, Ui.Yellow);
            var historyTab = Ui.Button(root, "MATCH HISTORY", 334f, 114f, 260f, 56f, Ui.White);
            Ui.Panel(root, "TasksSelectedIndicator", 64f, 170f, 260f, 5f, Ui.Navy);

            // Subtitle & Total Progress Badge with Trophy Sprite
            Ui.Text(root, "Complete feats to earn Coins and review combat history", 64f, 180f, 850f, 32f, 21f, Ui.Slate);
            var trophySprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "Achievements/icon-trophy.png");
            if (trophySprite != null)
            {
                var compBadge = Ui.Panel(root, "Badge 4 / 12 COMPLETED  ·  33%", 1160f, 114f, 400f, 52f, Ui.White);
                var tIcon = Ui.Panel(compBadge, "TrophyIcon", 12f, 6f, 40f, 40f, Color.white, false);
                var tImg = tIcon.GetComponent<Image>();
                tImg.sprite = trophySprite;
                tImg.preserveAspect = true;
                Ui.Text(compBadge, "4 / 12 COMPLETED  ·  33%", 60f, 0f, 328f, 52f, 20f, Ui.Navy, true, TextAlignmentOptions.MidlineLeft);
            }
            else
            {
                Ui.Badge(root, "4 / 12 COMPLETED  ·  33%", 1200f, 114f, 360f, Ui.White);
            }

            // ==================== CONTAINER 1: ACHIEVEMENTS LIST ====================
            var tasksContainer = Ui.Panel(root, "TasksContainer", 64f, 222f, 1472f, 650f, Color.clear, false);

            // Category Filter Buttons
            Ui.Button(tasksContainer, "ALL", 0f, 0f, 140f, 46f, Ui.White);
            Ui.Button(tasksContainer, "COMBAT", 150f, 0f, 170f, 46f, Ui.White);
            Ui.Button(tasksContainer, "CREATION", 330f, 0f, 180f, 46f, Ui.White);
            Ui.Button(tasksContainer, "TRAINING", 520f, 0f, 180f, 46f, Ui.White);
            Ui.Panel(tasksContainer, "FilterAllLine", 0f, 46f, 140f, 4f, Ui.Yellow);

            // Grid of Achievement Cards (2 columns x 4 rows)
            Feat[] feats =
            {
                new Feat("FIRST BLOOD", "Win your first battle against CPU", "1 / 1", 1f, "+100 🪙", "CLAIMED", "punch"),
                new Feat("MOVE ARTISAN", "Create and save your first custom move", "1 / 1", 1f, "+100 🪙", "CLAIM", "punch"),
                new Feat("5-WIN STREAK", "Achieve a consecutive 5-win streak", "3 / 5", 0.6f, "+300 🪙", "3/5", "kick"),
                new Feat("IRON WALL", "Block 20 incoming attacks with Guard", "14 / 20", 0.7f, "+150 🪙", "14/20", "guard"),
                new Feat("COMBO MASTER", "Execute a 3-hit combo in a single exchange", "3 / 3", 1f, "+200 🪙", "CLAIM", "kick"),
                new Feat("FLAWLESS VICTORY", "Win a match without taking any damage", "0 / 1", 0f, "+250 🪙", "0/1", "guard"),
                new Feat("MOVE COLLECTOR", "Save 5 custom moves in your move library", "2 / 5", 0.4f, "+250 🪙", "2/5", "punch"),
                new Feat("TRAINING DEDICATION", "Practice in the Training Gym for 3 minutes", "3 / 3", 1f, "+100 🪙", "CLAIMED", "guard")
            };

            float cardW = 720f, cardH = 132f, gapX = 32f, gapY = 16f, startY = 60f;
            for (int i = 0; i < feats.Length; i++)
            {
                float col = i % 2;
                float row = i / 2;
                float x = col * (cardW + gapX);
                float y = startY + row * (cardH + gapY);

                var card = Ui.Panel(tasksContainer, "Card_" + i, x, y, cardW, cardH, Ui.White);

                // Icon Box
                var iconBox = Ui.Panel(card, "IconBox", 14f, 14f, 96f, 104f, Ui.Mist);
                Ui.Stickman(iconBox, 8f, 6f, 0.32f, feats[i].status == "CLAIMED" ? Ui.Teal : Ui.Navy, feats[i].pose);

                // Title & Description
                Ui.Text(card, feats[i].title, 122f, 12f, 380f, 34f, 24f, Ui.Navy, true);
                Ui.Text(card, feats[i].desc, 122f, 44f, 380f, 28f, 18f, Ui.Slate);

                // Progress Bar
                var progBg = Ui.Panel(card, "ProgBg", 122f, 84f, 320f, 22f, Ui.Mist);
                float fillW = Mathf.Clamp01(feats[i].ratio) * 320f;
                if (fillW > 0)
                {
                    Color fillColor = feats[i].ratio >= 1f ? Ui.Yellow : Ui.Teal;
                    Ui.Panel(progBg, "ProgFill", 0f, 0f, fillW, 22f, fillColor);
                }
                Ui.Text(card, feats[i].progress, 452f, 80f, 80f, 28f, 19f, Ui.Navy, true);

                // Reward & Action State
                Ui.Text(card, feats[i].reward, 540f, 16f, 160f, 34f, 24f, Ui.Navy, true, TextAlignmentOptions.Center);
                if (feats[i].status == "CLAIM")
                {
                    Ui.Button(card, "CLAIM", 544f, 54f, 154f, 62f, Ui.Yellow);
                }
                else if (feats[i].status == "CLAIMED")
                {
                    var claimedBadge = Ui.Panel(card, "ClaimedBadge", 544f, 58f, 154f, 54f, Ui.Mist);
                    Ui.Text(claimedBadge, "CLAIMED", 0f, 0f, 154f, 54f, 20f, Ui.Slate, true, TextAlignmentOptions.Center);
                }
                else
                {
                    var progBadge = Ui.Panel(card, "ProgBadge", 544f, 58f, 154f, 54f, Ui.Mist);
                    Ui.Text(progBadge, feats[i].status, 0f, 0f, 154f, 54f, 20f, Ui.Teal, true, TextAlignmentOptions.Center);
                }
            }

            // ==================== CONTAINER 2: MATCH HISTORY (Initially inactive) ====================
            var historyContainer = Ui.Panel(root, "HistoryContainer", 64f, 222f, 1472f, 650f, Color.clear, false);
            historyContainer.gameObject.SetActive(false);

            // History Overall Stats Banner
            var banner = Ui.Panel(historyContainer, "StatsBanner", 0f, 0f, 1472f, 64f, Ui.Navy);
            var bannerText = Ui.Text(banner, "TOTAL MATCHES: 24    |    WINS: 18 (75% WIN RATE)    |    WIN STREAK: 5    |    COINS EARNED: +2,400 COINS",
                20f, 0f, 1432f, 64f, 22f, Ui.White, true, TextAlignmentOptions.Center);
            bannerText.gameObject.name = "StatsBannerText";

            // History Match Cards (Sample Database Records)
            MatchEntry[] matches =
            {
                new MatchEntry("VICTORY", Ui.Yellow, "VS COMPUTER", "10 minutes ago", "42s", "HP: 75%", "Max Combo: 4 Hits", "+100 🪙"),
                new MatchEntry("VICTORY", Ui.Yellow, "VS COMPUTER", "1 hour ago", "58s", "HP: 30%", "Max Combo: 6 Hits", "+150 🪙"),
                new MatchEntry("DEFEAT", Ui.Coral, "VS COMPUTER", "2 hours ago", "35s", "HP: 0%", "Max Combo: 2 Hits", "+20 🪙"),
                new MatchEntry("VICTORY", Ui.Yellow, "VS COMPUTER (FLAWLESS)", "Yesterday", "26s", "HP: 100%", "Max Combo: 5 Hits", "+250 🪙"),
                new MatchEntry("DOUBLE KO", Ui.Slate, "VS COMPUTER", "Yesterday", "60s", "HP: 0%", "Max Combo: 4 Hits", "+50 🪙")
            };

            float hCardW = 1472f, hCardH = 100f, hGapY = 14f, hStartY = 80f;
            for (int j = 0; j < matches.Length; j++)
            {
                float hy = hStartY + j * (hCardH + hGapY);
                var hCard = Ui.Panel(historyContainer, "Match_" + j, 0f, hy, hCardW, hCardH, Ui.White);

                // Result Badge
                var rBadge = Ui.Panel(hCard, "ResBadge", 16f, 16f, 200f, 68f, matches[j].color);
                Ui.Text(rBadge, matches[j].result, 0f, 0f, 200f, 68f, 26f, Ui.Navy, true, TextAlignmentOptions.Center);

                // Mode & Time
                Ui.Text(hCard, matches[j].mode, 236f, 16f, 360f, 36f, 25f, Ui.Navy, true);
                Ui.Text(hCard, matches[j].timeAgo, 236f, 52f, 360f, 30f, 20f, Ui.Slate);

                // Stats Details
                Ui.Text(hCard, matches[j].duration + "   ·   " + matches[j].hp + "   ·   " + matches[j].combo,
                    600f, 32f, 550f, 36f, 24f, Ui.Navy);

                // Coins Earned
                var coinPill = Ui.Panel(hCard, "CoinPill", 1250f, 20f, 190f, 60f, Ui.Mist);
                Ui.Text(coinPill, matches[j].coins, 0f, 0f, 190f, 60f, 26f, Ui.Navy, true, TextAlignmentOptions.Center);
            }

            return root;
        }
    }
}
