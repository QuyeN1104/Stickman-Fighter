using UnityEngine;

namespace StickFighter
{
    public sealed partial class PrototypeFighter
    {
        internal bool ApplyHit(CombatHit hit)
        {
            if (!Alive) return false;
            Health = Mathf.Max(0, Health - hit.Damage);
            bool keepAuthoredAttack = IsPlayingAuthoredAttack;
            if (!hit.Protected || !Alive)
            {
                bool held = guardButtonHeld;
                var selection = guardSelection;
                if (keepAuthoredAttack) CancelPendingInput();
                else CancelInput();
                if (Alive) { guardButtonHeld = held; guardSelection = selection; }
            }
            controller.ReceiveDirectionalImpact(hit.Damage, hit.Impulse, hit.Direction, !Alive, keepAuthoredAttack);
            controller.HostedGuarding = IsGuarding;
            if (!Alive) controlsEnabled = false;
            return true;
        }

        internal void PublishHit(CombatHit hit, bool knockout)
        {
            Damaged?.Invoke(this);
            hit.Attacker.Feedback?.Invoke(ImpactCue(hit), hit.Contact);
            if (!IsTrainingDummy && !hit.Protected) Feedback?.Invoke("hurt", hit.Contact);
            if (knockout)
            {
                Feedback?.Invoke("ko", hit.Contact);
                KnockedOut?.Invoke(this);
            }
        }

        private string ImpactCue(CombatHit hit)
        {
            if (hit.Protected) return "block";
            if (hit.Kick) return "stronghit";
            if (hit.Damage >= AttackProfile.For(MoveKind.Punch).Damage + 3) return "strongpunch";
            return IsTrainingDummy ? "dummy" : "hit";
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!Alive || !ControlsEnabled || collision.relativeVelocity.sqrMagnitude < 4f || collision.contactCount == 0) return;
            PhysicalImpact?.Invoke(collision.GetContact(0).point);
        }
    }
}
