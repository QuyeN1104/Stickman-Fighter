using UnityEngine;

namespace StickFighter
{
    public sealed partial class PrototypeFighter
    {
        public void SetGuardHeld(bool held, MoveDefinition move = null)
        {
            guardButtonHeld = held; guardStaminaBlocked = false;
            if (!held) { if (guardFromButton) EndGuard(); return; }
            if (!Alive || !ControlsEnabled) { guardButtonHeld = false; return; }
            guardSelection = move ?? guardSelection ?? MoveFactory.Guard();
            if (IsGuarding && GuardRules.SameMotion(guardMove, guardSelection))
            { guardFromButton = true; return; }
            if (!StartGuard(guardSelection, true)) guardRetry = .04f;
        }

        private bool StartGuard(MoveDefinition move, bool held)
        {
            guardStaminaBlocked = false;
            if (!Alive || !ControlsEnabled || controller.IsHitReacting || controller.IsDashing || move == null || move.kind != MoveKind.Guard
                || MoveValidator.Validate(move) != null) return false;
            if (IsGuarding && GuardRules.SameMotion(guardMove, move)) return true;
            controller.GetHostedAngles(entryAngles);
            float cost = GuardRules.Cost(move, controller.Proportions, entryAngles, guardSettings);
            guardStaminaBlocked = Finite(cost) && cost > Stamina;
            if (!Finite(cost) || guardStaminaBlocked) return false;
            var snapshot = MoveFactory.Clone(move);
            float complexity = GuardRules.Complexity(snapshot, controller.Proportions);
            if (!Finite(complexity)) return false;
            attack = pending = null; pendingAuthored = false; profile = null; contacts.Reset(); previousStrikeCount = 0;
            elapsed = duration = recovery = 0f;
            controller.CancelHostedInput();
            guardMove = snapshot; guardSelection = snapshot; guardFromButton = guardButtonHeld = held;
            guardElapsed = 0f; guardComplexity = complexity; LastGuardCost = cost;
            Stamina = Mathf.Max(0f, Stamina - cost);
            controller.HostedGuarding = true;
            return true;
        }

        private void EndGuard()
        {
            guardMove = null; guardElapsed = 0f; guardComplexity = 0f; guardFromButton = false;
            if (controller != null) controller.HostedGuarding = false;
        }
    }
}
