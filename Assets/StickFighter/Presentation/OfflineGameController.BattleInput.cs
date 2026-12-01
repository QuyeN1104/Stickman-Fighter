using UnityEngine;
using UnityEngine.InputSystem;

namespace StickFighter
{
    public sealed partial class OfflineGameController
    {
        private void BindCombat(string id)
        {
            var root = views[id].transform;
            var left = Find(root, "Button LEFT").gameObject.AddComponent<HeldControl>();
            var right = Find(root, "Button RIGHT").gameObject.AddComponent<HeldControl>();
            left.Changed += value => leftHeld = value;
            right.Changed += value => rightHeld = value;
            var jump = Find(root, "Button JUMP").gameObject.AddComponent<HeldControl>();
            jump.Changed += value =>
            {
                jumpHeld = value;
                if (value && CanPlay) player.Jump();
            };
            Bind(id, "Button JUMP", () => { });
            var controls = root.gameObject.AddComponent<CombatControls>();
            controls.Initialize(root, Attack, OnTouchGuard, DashSoloPlayer,
                button => gestureMoves[SkillBindingsPanel.StorageSlot(button)],
                () => guardLoadouts[0].name, bindingPanel.KeyLabel);
            combatControls.Add(controls);
            if (id == "Training")
            {
                Bind(id, "Button RESET", ResetMatch);
                var backIcon = Find(views["Battle"].transform, "BackIcon")?.GetComponent<UnityEngine.UI.Image>();
                controls.BindTrainingDraft(PlayDraftMove, backIcon != null ? backIcon.sprite : null);
                Bind(id, "Button HOME", () => Navigate(IsDraftTraining ? "Back" : "Home"));
            }
            else
            {
                var previewRes = Find(root, "Button PREVIEW RESULT");
                if (previewRes != null) previewRes.gameObject.SetActive(false);
            }
        }

        private bool CanPlay => matchActive && !paused && !ended && !knockoutPending && player != null;
        private bool IsDraftTraining => matchActive && training && testMove != null;

        private void DashSoloPlayer()
        {
            if (!CanPlay || localDuel != null) return;
            player.Move((rightHeld ? 1 : 0) - (leftHeld ? 1 : 0));
            player.Dash();
        }

        private void OnTouchGuard(bool held)
        {
            touchGuardHeld = held;
            ApplyGuardInput();
        }
        private void ApplyGuardInput()
        {
            if (player == null || localDuel != null) return;
            bool held = CanPlay && (touchGuardHeld || keyboardGuardHeld);
            player.SetGuardHeld(held, held ? guardLoadouts[0] : null);
        }

        private void Attack(int slot)
        {
            if (!CanPlay || localDuel != null || slot < 0 || slot >= SkillLoadout.AttackButtons) return;
            int index = SkillBindingsPanel.StorageSlot(slot);
            PlayMove(gestureMoves[index], !SkillLoadout.IsBuiltin(bindingIds[index]));
        }

        private void PlayDraftMove()
        {
            if (CanPlay && IsDraftTraining) PlayMove(testMove, true);
        }

        private void PlayMove(MoveDefinition move, bool authored)
        {
            player.Move((rightHeld ? 1 : 0) - (leftHeld ? 1 : 0));
            bool accepted = authored ? player.AttackAuthored(move) : player.Attack(move);
            if (!accepted && move.kind == MoveKind.Guard) Notify("Not enough stamina or fighter is recovering.");
        }

        private void Update()
        {
            if (notice != null && Time.unscaledTime > noticeUntil) notice.transform.parent.gameObject.SetActive(false);
            if (managementPanel != null && managementPanel.IsOpen)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) managementPanel.Close();
                return;
            }
            if (savePanel != null && savePanel.IsOpen)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) savePanel.Close();
                return;
            }
            if (bindingPanel != null && bindingPanel.IsOpen)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) bindingPanel.Close();
                else bindingPanel.ReadKey(Keyboard.current);
                return;
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (IsDraftTraining && current == "Training") { Navigate("Back"); return; }
                if (matchActive && !paused && !ended) Pause(); else Navigate("Back");
            }
            if (knockoutPending && matchActive && !ended)
            {
                RefreshHealth();
                if (!paused && timeEffects.RoundFinished && !player.IsPlayingAuthoredAttack
                    && !opponent.IsPlayingAuthoredAttack) FinishKnockout();
                return;
            }
            if (!CanPlay) return;
            var keyboard = Keyboard.current;
            if (localDuel != null)
            {
                ReadLocalDuelInput(keyboard);
                matchTime += Time.deltaTime;
                RefreshHealth();
                return;
            }
            float axis = (rightHeld ? 1 : 0) - (leftHeld ? 1 : 0);
            bool heldJump = jumpHeld;
            if (keyboard != null)
            {
                if (keyboard.leftCtrlKey.wasPressedThisFrame) DashSoloPlayer();
                for (int skill = 0; skill < SkillLoadout.AttackButtons; skill++)
                    if (keyboard[bindingPanel.KeyFor(skill)].wasPressedThisFrame) Attack(skill);
                if (keyboard.uKey.wasPressedThisFrame) PlayDraftMove();
                bool heldGuard = keyboard[bindingPanel.KeyFor(3)].isPressed;
                if (heldGuard != keyboardGuardHeld) { keyboardGuardHeld = heldGuard; ApplyGuardInput(); }
            }
            player.SetJumpHeld(heldJump);
            player.Move(axis);
            matchTime += Time.deltaTime;
            if (!training) RunComputer();
            RefreshHealth();
        }

        private void ReleaseControls()
        {
            leftHeld = rightHeld = jumpHeld = touchGuardHeld = keyboardGuardHeld = false;
            localGuardHeld[0] = localGuardHeld[1] = false;
            foreach (var screen in screens)
                foreach (var control in screen.GetComponentsInChildren<HeldControl>(true)) control.Release();
        }

        private void OnApplicationFocus(bool focused) { if (!focused && matchActive) Pause(); }
        private void OnApplicationPause(bool suspended) { if (suspended && matchActive) Pause(); }
    }
}
