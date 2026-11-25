using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed partial class OfflineGameController
    {
        private void InitializeProgression()
        {
            wallet = new CurrencyWallet(Path.Combine(Application.persistentDataPath, "economy-v1.json"));
            wallet.CoinsChanged += _ => RefreshHomeWallet();
            matchHistory = new MatchHistoryDatabase(Path.Combine(Application.persistentDataPath, "match-history-v1.json"));
            achievementManager = new AchievementManager(Path.Combine(Application.persistentDataPath, "achievements-v1.json"));
            shopManager = new ShopManager(Path.Combine(Application.persistentDataPath, "inventory-v1.json"));
            shopManager.ItemEquipped += _ => RefreshCustomizeGear();
            if (views.ContainsKey("Achievements"))
            {
                achievementsController = gameObject.AddComponent<AchievementsViewController>();
                achievementsController.Initialize(views["Achievements"].transform, achievementManager, matchHistory, wallet, cue => feedback.Cue(cue));
            }
            if (views.ContainsKey("Shop"))
            {
                shopController = gameObject.AddComponent<ShopViewController>();
                shopController.Initialize(views["Shop"].transform, shopManager, wallet, cue => feedback.Cue(cue));
                shopController.MovePackPurchased += OnShopMovePackPurchased;
            }
            if (views.ContainsKey("Library"))
            {
                var shopSprites = views.ContainsKey("Shop") ? views["Shop"].GetComponent<ShopSpriteLibrary>() : null;
                customizeGearController = gameObject.AddComponent<CustomizeGearController>();
                customizeGearController.Initialize(views["Library"].transform, shopManager, shopSprites,
                    cue => feedback.Cue(cue), Navigate, RefreshCustomizeGear);
            }
            RefreshHomeWallet();
            RefreshCustomizeGear();
        }

        private void RefreshHomeWallet()
        {
            if (wallet == null || !views.ContainsKey("Home")) return;
            var wTxt = Find(views["Home"].transform, "WalletText")?.GetComponent<TextMeshProUGUI>();
            if (wTxt != null) wTxt.text = $"{wallet.Coins:N0}";
        }

        private void RefreshCustomizeGear()
        {
            if (shopManager == null || !views.ContainsKey("Library")) return;
            var gearPill = Find(views["Library"].transform, "EquippedGearPill");
            if (gearPill == null) return;
            var spriteLib = views.ContainsKey("Shop") ? views["Shop"].GetComponent<ShopSpriteLibrary>() : null;
            var skinImg = gearPill.Find("EquippedSkinIcon")?.GetComponent<Image>();
            if (skinImg != null && spriteLib != null)
            {
                var sp = spriteLib.GetSprite(shopManager.EquippedSkinId);
                if (sp != null) skinImg.sprite = sp;
            }
            var accObj = gearPill.Find("EquippedAccIcon")?.gameObject;
            if (accObj != null && spriteLib != null)
            {
                bool hasAcc = !string.IsNullOrEmpty(shopManager.EquippedAccessoryId);
                accObj.SetActive(hasAcc);
                if (hasAcc) accObj.GetComponent<Image>().sprite = spriteLib.GetSprite(shopManager.EquippedAccessoryId);
            }
            var gearTxt = gearPill.Find("EquippedGearText")?.GetComponent<TextMeshProUGUI>();
            if (gearTxt != null)
            {
                string label = shopManager.EquippedSkinId.Replace("skin_", "").ToUpperInvariant();
                if (!string.IsNullOrEmpty(shopManager.EquippedAccessoryId))
                    label += " + " + shopManager.EquippedAccessoryId.Replace("acc_", "").ToUpperInvariant();
                gearTxt.text = label;
            }
        }

        private void OnShopMovePackPurchased(string packId)
        {
            if (store == null) return;
            MoveKind kind = packId == "move_tornado" ? MoveKind.Kick : packId == "move_ironwall" ? MoveKind.Guard : MoveKind.Punch;
            var move = MoveFactory.CreateDefault(kind);
            move.name = packId == "move_uppercut" ? "Dragon Uppercut"
                : packId == "move_tornado" ? "Tornado Kick"
                : "Iron Wall Guard";
            if (store.Create(move, out _))
            {
                ReloadLibrary();
                achievementManager?.OnMoveSaved(library.Count);
                Notify($"Unlocked {move.name} in CUSTOMIZE!");
            }
        }

        private void OnCombatHitResolved(CombatHit hit)
        {
            if (!matchActive || training) return;
            if (hit.Attacker == player)
            {
                if (!hit.Protected)
                {
                    matchDamageDealt += hit.Damage;
                    if (Time.time - lastPlayerHitTime <= 1.8f) matchCurrentCombo++;
                    else matchCurrentCombo = 1;
                    lastPlayerHitTime = Time.time;
                    if (matchCurrentCombo > matchMaxCombo) matchMaxCombo = matchCurrentCombo;
                }
            }
            else if (hit.Victim == player)
            {
                if (hit.Protected) matchGuardBlocks++;
                else matchCurrentCombo = 0;
            }
        }

        private void FinishKnockout()
        {
            ended = paused = true;
            timeEffects.SetPaused(true);
            feedback.SetPaused(true);
            RefreshHealth();
            if (training) { Notify("KO — reset the round to train again."); return; }
            var outcome = RoundResults.Evaluate(player.Health, opponent.Health);
            bool draw = outcome == RoundOutcome.Draw;
            bool won = outcome == RoundOutcome.PlayerWon;
            Find(views["Results"].transform, "Text VICTORY!").GetComponent<TextMeshProUGUI>().text = draw ? "DOUBLE KO / DRAW" : "VICTORY!";
            Find(views["Results"].transform, "Text YOU  1  :  0  COMPUTER").GetComponent<TextMeshProUGUI>().text
                = draw ? "BOTH FIGHTERS KNOCKED OUT" : "YOU  1  :  0  COMPUTER";
            feedback.Cue(draw ? "ko" : won ? "victory" : "defeat");
            int coinsEarned = won ? 100 : draw ? 50 : 20;
            wallet?.AddCoins(coinsEarned);

            int playerHpPct = Mathf.RoundToInt(player.Health * 100f);
            int opponentHpPct = Mathf.RoundToInt(opponent.Health * 100f);
            string outcomeStr = won ? "VICTORY" : draw ? "DOUBLE KO" : "DEFEAT";

            int currentStreak = 0;
            if (matchHistory != null)
            {
                matchHistory.GetStats(out _, out _, out currentStreak, out _);
            }
            if (won) currentStreak++; else if (!draw) currentStreak = 0;

            var record = new MatchRecord(null, "VS COMPUTER", "Bot", outcomeStr,
                matchTime, playerHpPct, opponentHpPct, matchMaxCombo, matchDamageDealt, matchGuardBlocks, coinsEarned);
            matchHistory?.RecordMatch(record);

            achievementManager?.OnMatchFinished(won, player.Health >= 1f, matchMaxCombo, matchGuardBlocks, currentStreak);
            string targetScreen = draw || won ? "Results" : "Defeat";
            var rewardText = Find(views[targetScreen].transform, "RewardText")?.GetComponent<TextMeshProUGUI>();
            if (rewardText != null) rewardText.text = $"+{coinsEarned}";
            Show(targetScreen);
        }
    }
}
