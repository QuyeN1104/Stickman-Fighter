using System;
using System.Collections.Generic;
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
        private RectTransform filterLine;

        private string activeCategory = "All";

        public void Initialize(Transform screenRoot, AchievementManager achievements,
            MatchHistoryDatabase history, CurrencyWallet currencyWallet, Action<string> feedbackCallback)
        {
            root = screenRoot;
            achievementManager = achievements;
            historyDb = history;
            wallet = currencyWallet;
            onFeedback = feedbackCallback;

            walletLabel = root.Find("WalletBadge")?.GetComponentInChildren<TextMeshProUGUI>();
            var compBadge = root.Find("CompletionBadge");
            badgeLabel = compBadge != null
                ? compBadge.Find("CompletionText")?.GetComponent<TextMeshProUGUI>()
                : root.Find("Badge 0 / 8 COMPLETED  ·  0%")?.GetComponentInChildren<TextMeshProUGUI>();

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

            BindCategoryFilters();
            Refresh();
        }

        private void BindCategoryFilters()
        {
            if (tasksContainer == null) return;
            var t = tasksContainer.transform;
            filterLine = t.Find("FilterAllLine")?.GetComponent<RectTransform>();

            BindFilterButton(t.Find("Button ALL"), "All", 0f, 140f);
            BindFilterButton(t.Find("Button COMBAT"), "Combat", 150f, 170f);
            BindFilterButton(t.Find("Button CREATION"), "Creation", 330f, 180f);
            BindFilterButton(t.Find("Button TRAINING"), "Training", 520f, 180f);
        }

        private void BindFilterButton(Transform btnTransform, string category, float lineX, float lineW)
        {
            var btn = btnTransform != null ? btnTransform.GetComponent<Button>() : null;
            if (btn == null) return;
            btn.onClick.AddListener(() =>
            {
                activeCategory = category;
                onFeedback?.Invoke("select");
                if (filterLine != null)
                {
                    filterLine.anchoredPosition = new Vector2(lineX, -46f);
                    filterLine.sizeDelta = new Vector2(lineW, 4f);
                }
                RefreshFeatCards();
            });
        }

        public void Refresh()
        {
            if (walletLabel != null && wallet != null)
                walletLabel.text = $"{wallet.Coins:N0}";

            if (achievementManager != null && badgeLabel != null)
            {
                achievementManager.GetSummary(out int completed, out int total);
                badgeLabel.text = $"{completed} / {total} COMPLETED";
            }

            RefreshFeatCards();
            RefreshHistory();
        }

        private List<AchievementDefinition> GetFilteredFeats()
        {
            var list = new List<AchievementDefinition>();
            if (achievementManager == null) return list;
            foreach (var a in achievementManager.GetAll())
            {
                if (activeCategory == "All" || string.Equals(a.category, activeCategory, StringComparison.OrdinalIgnoreCase))
                    list.Add(a);
            }
            return list;
        }

        private void RefreshFeatCards()
        {
            if (tasksContainer == null || achievementManager == null) return;
            var filtered = GetFilteredFeats();

            for (int i = 0; i < 8; i++)
            {
                var card = tasksContainer.transform.Find("Card_" + i);
                if (card == null) continue;

                if (i >= filtered.Count)
                {
                    card.gameObject.SetActive(false);
                    continue;
                }

                card.gameObject.SetActive(true);
                var feat = filtered[i];

                var titleTxt = card.Find("TitleText")?.GetComponent<TextMeshProUGUI>();
                if (titleTxt != null) titleTxt.text = feat.title;

                var descTxt = card.Find("DescText")?.GetComponent<TextMeshProUGUI>();
                if (descTxt != null) descTxt.text = feat.description;

                var progText = card.Find("ProgText")?.GetComponent<TextMeshProUGUI>();
                if (progText != null) progText.text = $"{feat.current} / {feat.target}";

                var rewardPill = card.Find("RewardPill");
                var rewardTxt = rewardPill != null ? rewardPill.Find("RewardText")?.GetComponent<TextMeshProUGUI>() : null;
                if (rewardTxt != null) rewardTxt.text = $"+{feat.reward}";

                var progBg = card.Find("ProgBg");
                if (progBg != null)
                {
                    var fill = progBg.Find("ProgFill")?.GetComponent<RectTransform>();
                    if (fill != null)
                    {
                        fill.sizeDelta = new Vector2(Mathf.Clamp01(feat.Ratio) * 310f, 22f);
                        var fillImg = fill.GetComponent<Image>();
                        if (fillImg != null)
                            fillImg.color = feat.IsCompleted ? new Color(1f, .91f, .23f) : new Color(.031f, .498f, .608f);
                    }
                }

                var claimBtnObj = card.Find("Button CLAIM")?.gameObject;
                var claimedBadge = card.Find("ClaimedBadge")?.gameObject;
                var progBadge = card.Find("ProgBadge")?.gameObject;

                if (claimBtnObj != null)
                {
                    var btn = claimBtnObj.GetComponent<Button>();
                    if (btn != null)
                    {
                        string featId = feat.id;
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() =>
                        {
                            if (achievementManager.TryClaim(featId, wallet))
                            {
                                onFeedback?.Invoke("reward");
                                Refresh();
                                GameplayUi.EnsureMenuFocus(root.gameObject, root.Find("Button ACHIEVEMENTS")?.GetComponent<Button>());
                            }
                        });
                    }
                }

                if (feat.claimed)
                {
                    if (claimBtnObj != null) claimBtnObj.SetActive(false);
                    if (progBadge != null) progBadge.SetActive(false);
                    if (claimedBadge != null) claimedBadge.SetActive(true);
                }
                else if (feat.IsCompleted)
                {
                    if (claimedBadge != null) claimedBadge.SetActive(false);
                    if (progBadge != null) progBadge.SetActive(false);
                    if (claimBtnObj != null) claimBtnObj.SetActive(true);
                }
                else
                {
                    if (claimBtnObj != null) claimBtnObj.SetActive(false);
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
                banner.text = $"TOTAL MATCHES: {total}    |    WINS: {wins} ({winRate}% WIN RATE)    |    WIN STREAK: {streak}    |    COINS EARNED: +{coins:N0}";
            }

            var records = historyDb.GetAll();
            var emptyPanel = historyContainer.transform.Find("EmptyHistoryPanel")?.gameObject;
            if (emptyPanel != null) emptyPanel.SetActive(records.Count == 0);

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

                    var titleText = hCard.Find("ModeText")?.GetComponent<TextMeshProUGUI>();
                    if (titleText != null) titleText.text = r.mode;

                    var timeText = hCard.Find("TimeText")?.GetComponent<TextMeshProUGUI>();
                    if (timeText != null) timeText.text = r.dateString;

                    var statsText = hCard.Find("StatsDetails")?.GetComponent<TextMeshProUGUI>();
                    if (statsText != null) statsText.text = $"{r.durationSeconds:F0}s   ·   HP: {r.playerHpPercent}%   ·   Combo: {r.maxCombo} Hits";

                    var coinPill = hCard.Find("CoinPill");
                    var coinText = coinPill != null ? coinPill.Find("CoinText")?.GetComponent<TextMeshProUGUI>() : null;
                    if (coinText != null) coinText.text = $"+{r.coinsEarned}";
                }
                else
                {
                    hCard.gameObject.SetActive(false);
                }
            }
        }
    }
}
