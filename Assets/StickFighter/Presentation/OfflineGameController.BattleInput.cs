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
            controls.Initialize(root, Attack, OnTouchGuard,
                OpenBindings, (button, gesture) => button == 0 && gesture == SkillGesture.Tap && testMove != null
                    ? testMove.name : gestureMoves[SkillLoadout.Index(button, gesture)].name,
                gesture => guardLoadouts[(int)gesture].name);
            combatControls.Add(controls);
            if (id == "Training") Bind(id, "Button RESET", ResetMatch);
            else
            {
                var previewRes = Find(root, "Button PREVIEW RESULT");
                if (previewRes != null) previewRes.gameObject.SetActive(false);
            }
        }

        private bool CanPlay => matchActive && !paused && !ended && !knockoutPending && player != null;

        private void OnTouchGuard(bool held, SkillGesture direction)
        {
            touchGuardHeld = held; heldGuardDirection = direction;
            ApplyGuardInput();
        }
        private void ApplyGuardInput()
        {
            if (player == null) return;
            bool held = CanPlay && (touchGuardHeld || keyboardGuardHeld);
            player.SetGuardHeld(held, held ? guardLoadouts[(int)(touchGuardHeld ? heldGuardDirection : SkillGesture.Tap)] : null);
        }

        private void Attack(int slot, SkillGesture gesture)
        {
            if (!CanPlay || slot < 0 || slot >= SkillLoadout.AttackButtons) return;
            player.Move((rightHeld ? 1 : 0) - (leftHeld ? 1 : 0));
            int index = SkillLoadout.Index(slot, gesture);
            bool testingMove = index == 0 && testMove != null;
            var move = testingMove ? testMove : gestureMoves[index];
            bool accepted = testingMove || !SkillLoadout.IsBuiltin(bindingIds[index])
                ? player.AttackAuthored(move) : player.Attack(move);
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
                return;
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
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
            float axis = (rightHeld ? 1 : 0) - (leftHeld ? 1 : 0);
            bool heldJump = jumpHeld;
            if (keyboard != null)
            {
                if (keyboard.jKey.wasPressedThisFrame) Attack(0, SkillGesture.Tap);
                if (keyboard.kKey.wasPressedThisFrame) Attack(1, SkillGesture.Tap);
                if (keyboard.lKey.wasPressedThisFrame) Attack(2, SkillGesture.Tap);
                bool heldGuard = keyboard.leftShiftKey.isPressed || keyboard.iKey.isPressed;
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
            foreach (var controls in combatControls) controls.Release();
            foreach (var screen in screens)
                foreach (var control in screen.GetComponentsInChildren<HeldControl>(true)) control.Release();
        }

        private void OnApplicationFocus(bool focused) { if (!focused && matchActive) Pause(); }
        private void OnApplicationPause(bool suspended) { if (suspended && matchActive) Pause(); }
    }
}
