using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed class AchievementsViewController : MonoBehaviour
    {
        private Transform root;
        private AchievementManager achievementManager;
        private MatchHistoryDatabase historyDb;
        private CurrencyWallet wallet;
        private Action<string> onFeedback;

        private GameObject tasksContainer;
        private GameObject historyContainer;
        private TextMeshProUGUI walletLabel;
        private TextMeshProUGUI badgeLabel;
        private TextMeshProUGUI statsBanner;

        public void Initialize(Transform screenRoot, AchievementManager achievements,
            MatchHistoryDatabase history, CurrencyWallet currencyWallet, Action<string> feedbackCallback)
        {
            root = screenRoot;
            achievementManager = achievements;
            historyDb = history;
            wallet = currencyWallet;
            onFeedback = feedbackCallback;

            walletLabel = root.Find("WalletBadge")?.GetComponentInChildren<TextMeshProUGUI>();
            badgeLabel = root.Find("Badge 4 / 12 COMPLETED  ·  33%")?.GetComponentInChildren<TextMeshProUGUI>();

            tasksContainer = root.Find("TasksContainer")?.gameObject;
            historyContainer = root.Find("HistoryContainer")?.gameObject;

            var tasksTab = root.Find("Button ACHIEVEMENTS")?.GetComponent<Button>();
            var historyTab = root.Find("Button MATCH HISTORY")?.GetComponent<Button>();
            var indicator = root.Find("TasksSelectedIndicator")?.GetComponent<RectTransform>();

            if (tasksTab != null)
            {
                tasksTab.onClick.AddListener(() =>
                {
                    onFeedback?.Invoke("select");
                    if (tasksContainer != null) tasksContainer.SetActive(true);
                    if (historyContainer != null) historyContainer.SetActive(false);
                    if (indicator != null) indicator.anchoredPosition = new Vector2(64f, -170f);
                    Refresh();
                });
            }

            if (historyTab != null)
            {
                historyTab.onClick.AddListener(() =>
                {
                    onFeedback?.Invoke("select");
                    if (tasksContainer != null) tasksContainer.SetActive(false);
                    if (historyContainer != null) historyContainer.SetActive(true);
                    if (indicator != null) indicator.anchoredPosition = new Vector2(334f, -170f);
                    Refresh();
                });
            }

            BindFeatClaimButtons();
            Refresh();
        }

        public void Refresh()
        {
            if (walletLabel != null && wallet != null)
                walletLabel.text = $"{wallet.Coins:N0} COINS";

            if (achievementManager != null && badgeLabel != null)
            {
                achievementManager.GetSummary(out int completed, out int total);
                int pct = total > 0 ? (completed * 100) / total : 0;
                badgeLabel.text = $"{completed} / {total} COMPLETED  ·  {pct}%";
            }

            RefreshFeatCards();
            RefreshHistory();
        }

        private void BindFeatClaimButtons()
        {
            if (tasksContainer == null || achievementManager == null) return;
            var feats = achievementManager.GetAll();
            for (int i = 0; i < feats.Count; i++)
            {
                var card = tasksContainer.transform.Find("Card_" + i);
                if (card == null) continue;
                string featId = feats[i].id;
                var claimBtn = card.Find("Button CLAIM")?.GetComponent<Button>();
                if (claimBtn != null)
                {
                    claimBtn.onClick.RemoveAllListeners();
                    claimBtn.onClick.AddListener(() =>
                    {
                        if (achievementManager.TryClaim(featId, wallet))
                        {
                            onFeedback?.Invoke("reward");
                            Refresh();
                        }
                    });
                }
            }
        }

        private void RefreshFeatCards()
        {
            if (tasksContainer == null || achievementManager == null) return;
            var feats = achievementManager.GetAll();
            for (int i = 0; i < feats.Count; i++)
            {
                var card = tasksContainer.transform.Find("Card_" + i);
                if (card == null) continue;
                var feat = feats[i];

                var progText = card.Find("Text " + feat.progress)?.GetComponent<TextMeshProUGUI>();
                if (progText == null) progText = card.Find("ProgText")?.GetComponent<TextMeshProUGUI>();
                if (progText == null)
                {
                    foreach (Transform child in card)
                    {
                        if (child.name.StartsWith("Text ", StringComparison.Ordinal) && child.name.Contains("/"))
                        {
                            progText = child.GetComponent<TextMeshProUGUI>();
                            break;
                        }
                    }
                }
                if (progText != null) progText.text = $"{feat.current} / {feat.target}";

                var progBg = card.Find("ProgBg");
                if (progBg != null)
                {
                    var fill = progBg.Find("ProgFill")?.GetComponent<RectTransform>();
                    if (fill != null) fill.sizeDelta = new Vector2(Mathf.Clamp01(feat.Ratio) * 320f, 22f);
                }

                var claimBtn = card.Find("Button CLAIM")?.gameObject;
                var claimedBadge = card.Find("ClaimedBadge")?.gameObject;
                var progBadge = card.Find("ProgBadge")?.gameObject;

                if (feat.claimed)
                {
                    if (claimBtn != null) claimBtn.SetActive(false);
                    if (progBadge != null) progBadge.SetActive(false);
                    if (claimedBadge != null) claimedBadge.SetActive(true);
                }
                else if (feat.IsCompleted)
                {
                    if (claimedBadge != null) claimedBadge.SetActive(false);
                    if (progBadge != null) progBadge.SetActive(false);
                    if (claimBtn != null) claimBtn.SetActive(true);
                }
                else
                {
                    if (claimBtn != null) claimBtn.SetActive(false);
                    if (claimedBadge != null) claimedBadge.SetActive(false);
                    if (progBadge != null)
                    {
                        progBadge.SetActive(true);
                        var lbl = progBadge.GetComponentInChildren<TextMeshProUGUI>();
                        if (lbl != null) lbl.text = $"{feat.current}/{feat.target}";
                    }
                }
            }
        }

        private void RefreshHistory()
        {
            if (historyContainer == null || historyDb == null) return;

            historyDb.GetStats(out int total, out int wins, out int streak, out int coins);
            int winRate = total > 0 ? (wins * 100) / total : 0;

            var banner = historyContainer.transform.Find("StatsBanner")?.GetComponentInChildren<TextMeshProUGUI>();
            if (banner != null)
            {
                banner.text = $"TOTAL MATCHES: {total}    |    WINS: {wins} ({winRate}% WIN RATE)    |    WIN STREAK: {streak}    |    COINS EARNED: +{coins:N0} 🪙";
            }

            var records = historyDb.GetAll();
            for (int i = 0; i < 5; i++)
            {
                var hCard = historyContainer.transform.Find("Match_" + i);
                if (hCard == null) continue;
                if (i < records.Count)
                {
                    hCard.gameObject.SetActive(true);
                    var r = records[i];
                    var badge = hCard.Find("ResBadge");
                    var badgeText = badge?.GetComponentInChildren<TextMeshProUGUI>();
                    var badgeImg = badge?.GetComponent<Image>();
                    if (badgeText != null) badgeText.text = r.outcome;
                    if (badgeImg != null)
                    {
                        badgeImg.color = r.outcome == "VICTORY" ? new Color(1f, .91f, .23f)
                            : r.outcome == "DEFEAT" ? new Color(1f, .42f, .34f)
                            : new Color(.21f, .35f, .45f);
                    }

                    var titleText = hCard.Find("Text " + r.mode)?.GetComponent<TextMeshProUGUI>();
                    if (titleText != null) titleText.text = r.mode;

                    var timeText = hCard.Find("Text " + r.dateString)?.GetComponent<TextMeshProUGUI>();
                    if (timeText != null) timeText.text = r.dateString;

                    var statsText = hCard.Find("StatsDetails")?.GetComponent<TextMeshProUGUI>();
                    if (statsText != null) statsText.text = $"{r.durationSeconds:F0}s   ·   HP: {r.playerHpPercent}%   ·   Combo: {r.maxCombo} Hits";

                    var coinText = hCard.Find("CoinPill")?.GetComponentInChildren<TextMeshProUGUI>();
                    if (coinText != null) coinText.text = $"+{r.coinsEarned} 🪙";
                }
                else
                {
                    hCard.gameObject.SetActive(false);
                }
            }
        }
    }
}
