using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed partial class OfflineGameController
    {
        private void StartMatch(bool practice) => StartConfiguredMatch(practice, null);

        private void StartConfiguredMatch(bool practice, LocalDuelMatch duel)
        {
            StopMatch();
            localDuel = duel;
            if (!practice) testMove = null;
            training = practice;
            arena.gameObject.SetActive(true);
            var playerColor = duel != null ? duel.Colors[0] : shopManager?.GetEquippedSkinColor() ?? GameplayUi.Navy;
            var opponentColor = duel != null ? duel.Colors[1] : new Color(1f, .42f, .34f);
            player = CreateFighter("Player", new Vector2(-1.2f, 1.15f), 1, playerColor);
            if (duel == null && shopManager != null && !string.IsNullOrEmpty(shopManager.EquippedAccessoryId) && views.ContainsKey("Shop"))
            {
                var accSprite = views["Shop"].GetComponent<ShopSpriteLibrary>()?.GetWornAccessorySprite(shopManager.EquippedAccessoryId);
                if (accSprite != null) player.EquipAccessory(shopManager.EquippedAccessoryId, accSprite);
            }
            opponent = CreateFighter("Opponent", new Vector2(1.2f, 1.15f), -1, opponentColor);
            player.Exchange = opponent.Exchange = exchange;
            exchange.Clear();
            player.Target = opponent;
            // Local duels route both fighters through their own keyboard bindings.
            player.PlayerInput = duel == null;
            opponent.Target = player;
            opponent.IsTrainingDummy = practice;
            player.KnockedOut += OnKnockout;
            opponent.KnockedOut += OnKnockout;
            matchActive = true; paused = ended = knockoutPending = false;
            matchTime = aiDelay = 0;
            matchMaxCombo = matchCurrentCombo = matchGuardBlocks = matchDamageDealt = 0;
            lastPlayerHitTime = -10f;
            timeEffects.ResetRound();
            feedback.SetContext(true); feedback.SetPaused(false); feedback.Cue("ready");
            Show(practice ? "Training" : "Battle");
            RefreshHealth();
            RefreshCombatLabels();
            Notify(practice ? "Training" : "Fight!");
        }

        private PrototypeFighter CreateFighter(string label, Vector2 position, int facing, Color color)
        {
            var instance = Instantiate(prototypePrefab, arena, false);
            instance.name = label;
            var fighter = instance.GetComponent<PrototypeFighter>();
            fighter.Configure(position, facing, color);
            fighter.Feedback += (cue, point) => feedback.Cue(cue, point);
            fighter.Damaged += victim =>
            {
                feedback.Flash(victim.gameObject);
                RefreshHealth();
            };
            fighter.PhysicalImpact += point => { if (CanPlay) { timeEffects.Hit(); feedback.Cue("hit", point); } };
            fighter.Faulted += (victim, reason) =>
            {
                physicsFaulted = true;
                Pause();
                var resumeBtn = Find(views["Pause"].transform, "Button RESUME") ?? Find(views["Pause"].transform, "Button RESUME PREVIEW");
                if (resumeBtn != null) resumeBtn.GetComponentInChildren<TextMeshProUGUI>().text = "RESET ROUND";
                Notify(reason + " Reset the round to continue.", true);
            };
            return fighter;
        }

        private void OnKnockout(PrototypeFighter victim)
        {
            RefreshHealth();
            if (knockoutPending) return;
            knockoutPending = true;
            ReleaseControls();
            player.SetCinematic(true); opponent.SetCinematic(true);
            timeEffects.BeginKnockout();
        }

        private void LateUpdate()
        {
            // Project stamina after fighter Updates, including frames with menus or pause.
            if (matchActive) RefreshHealth();
            if (arenaTexture == null || arenaViewport == null) return;
            Vector2 size = arenaViewport.rect.size;
            float scale = Mathf.Min(1, 2048f / Mathf.Max(size.x, size.y));
            int width = Mathf.Max(1, Mathf.RoundToInt(size.x * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(size.y * scale));
            if (arenaTexture.width == width && arenaTexture.height == height) return;
            arenaTexture.Release();
            arenaTexture.width = width; arenaTexture.height = height;
            arenaTexture.Create();
            arenaCamera.aspect = width / (float)height;
        }

        private void RunComputer()
        {
            if (!opponent.Alive) return;
            float distance = player.Position.x - opponent.Position.x;
            opponent.Face(player.Position.x);
            opponent.Move(Mathf.Abs(distance) > 1.1f ? Mathf.Sign(distance) : 0);
            aiDelay -= Time.deltaTime;
            if (Mathf.Abs(distance) < 1.5f && aiDelay <= 0f)
            {
                opponent.Attack(UnityEngine.Random.value < .6f ? computerPunch : computerKick);
                aiDelay = UnityEngine.Random.Range(.8f, 1.3f);
            }
        }

        private readonly MoveDefinition computerPunch = MoveFactory.Punch(), computerKick = MoveFactory.Kick();

        private void ResetMatch()
        {
            if (!matchActive) return;
            player.ResetFighter(); opponent.ResetFighter();
            player.ControlsEnabled = opponent.ControlsEnabled = true;
            physicsFaulted = false;
            var resumeBtn = Find(views["Pause"].transform, "Button RESUME") ?? Find(views["Pause"].transform, "Button RESUME PREVIEW");
            if (resumeBtn != null) resumeBtn.GetComponentInChildren<TextMeshProUGUI>().text = "RESUME";
            ended = paused = knockoutPending = false; matchTime = aiDelay = 0;
            matchMaxCombo = matchCurrentCombo = matchGuardBlocks = matchDamageDealt = 0;
            lastPlayerHitTime = -10f;
            ReleaseControls(); feedback.ClearEffects(); feedback.SetPaused(false);
            exchange.Clear(); timeEffects.ResetRound();
            Show(training ? "Training" : "Battle");
            RefreshHealth();
        }

        private void Pause()
        {
            if (!matchActive || ended) return;
            paused = true;
            ReleaseControls(); player.CancelInput(); opponent.CancelInput();
            feedback.SetPaused(true);
            exchange.Clear(); timeEffects.SetPaused(true);
            Show("Pause");
        }

        private void Resume()
        {
            if (!matchActive || ended) { Navigate("Home"); return; }
            if (physicsFaulted) { ResetMatch(); return; }
            paused = false;
            timeEffects.SetPaused(false);
            feedback.SetPaused(false);
            Show(training ? "Training" : "Battle");
        }

        private void StopMatch()
        {
            ReleaseControls();
            if (training && matchTime > 0) achievementManager?.OnTrainingElapsed(matchTime);
            matchActive = paused = ended = physicsFaulted = knockoutPending = false;
            if (bindingPanel != null) bindingPanel.Close();
            if (savePanel != null) savePanel.Close();
            if (managementPanel != null) managementPanel.Close();
            if (exchange != null) exchange.Clear();
            if (timeEffects != null) timeEffects.ResetRound();
            if (player != null) { player.CancelInput(); player.gameObject.SetActive(false); Destroy(player.gameObject); }
            if (opponent != null) { opponent.CancelInput(); opponent.gameObject.SetActive(false); Destroy(opponent.gameObject); }
            player = opponent = null;
            localDuel = null;
            arena.gameObject.SetActive(false);
            if (feedback != null) { feedback.ClearEffects(); feedback.SetPaused(false); feedback.SetContext(false); }
        }

        private void OnDestroy()
        {
            if (timeEffects != null) timeEffects.ResetRound();
            if (arenaTexture != null) { arenaTexture.Release(); Destroy(arenaTexture); }
        }

        private void RefreshHealth()
        {
            if (player == null || opponent == null) return;
            string ko = knockoutPending && timeEffects.RevealKnockout
                ? RoundResults.Evaluate(player.Health, opponent.Health) == RoundOutcome.Draw ? "DOUBLE KO" : "KO" : "";
            foreach (var controls in combatControls) controls.SetState(player, opponent, timeEffects.Speed, ko, matchTime, CanPlay);
        }

        private void RefreshCombatLabels()
        {
            foreach (var controls in combatControls)
            {
                controls.Refresh();
                controls.SetTrainingDraft(IsDraftTraining ? testMove.name : null);
                if (controls.gameObject == views["Battle"]) controls.SetLocalDuel(localDuel);
            }
        }
    }
}
