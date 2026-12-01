using System.Collections.Generic;
using UnityEngine;

namespace StickFighter
{
    public readonly struct CombatHit
    {
        public readonly PrototypeFighter Attacker, Victim;
        public readonly int Damage;
        public readonly float Impulse;
        public readonly Vector2 Direction, Contact;
        public readonly bool Protected, Kick;
        public CombatHit(PrototypeFighter attacker, PrototypeFighter victim, int damage, float impulse,
            Vector2 direction, Vector2 contact, bool protectedHit, bool kick)
        {
            Attacker = attacker; Victim = victim; Damage = damage; Impulse = impulse;
            Direction = direction; Contact = contact; Protected = protectedHit; Kick = kick;
        }
    }

    [DefaultExecutionOrder(200)]
    public sealed class CombatExchange : MonoBehaviour
    {
        private const float DashSeparationGrace = .10f;
        private readonly List<CombatHit> pending = new List<CombatHit>(4);
        private readonly List<PrototypeFighter> sampled = new List<PrototypeFighter>(2);
        private PrototypeFighter dashFirst, dashSecond;
        private bool dashContactIgnored;
        private float dashSeparationTime;
        public event System.Action<Vector2> ContactResolved;
        public event System.Action<CombatHit> HitResolved;
        public void Sample(PrototypeFighter fighter) { if (sampled.Count < 2 && !sampled.Contains(fighter)) sampled.Add(fighter); }
        public void Enqueue(CombatHit hit)
        {
            if (pending.Count < 4 && hit.Attacker != null && hit.Victim != null) pending.Add(hit);
        }
        public void Clear() { pending.Clear(); sampled.Clear(); }

        internal void SetDashFighters(PrototypeFighter first, PrototypeFighter second)
        {
            SetDashContactIgnored(false);
            dashFirst = first;
            dashSecond = second;
            dashSeparationTime = 0f;
        }

        private void FixedUpdate()
        {
            if (dashFirst == null || dashSecond == null) return;
            if (dashFirst.IsDashing || dashSecond.IsDashing)
            {
                SetDashContactIgnored(true);
                dashSeparationTime = DashSeparationGrace;
            }
            else if (dashContactIgnored)
            {
                dashSeparationTime -= Time.fixedDeltaTime;
                if (dashSeparationTime <= 0f || !Physics2D.Distance(dashFirst.BodyCollider, dashSecond.BodyCollider).isOverlapped)
                    SetDashContactIgnored(false);
            }
        }

        private void SetDashContactIgnored(bool ignore)
        {
            if (dashContactIgnored == ignore) return;
            if (dashFirst != null && dashSecond != null
                && dashFirst.BodyCollider.isActiveAndEnabled && dashSecond.BodyCollider.isActiveAndEnabled)
                Physics2D.IgnoreCollision(dashFirst.BodyCollider, dashSecond.BodyCollider, ignore);
            dashContactIgnored = ignore;
        }
        private void LateUpdate()
        {
            if (Time.timeScale <= 0f) { Clear(); return; }
            // All authored poses are ready before either fighter probes the other's hurt regions.
            for (int i = 0; i < sampled.Count; i++) if (sampled[i] != null) sampled[i].CollectContacts();
            for (int i = 0; i < sampled.Count; i++) if (sampled[i] != null) sampled[i].FinishAttackFrame();
            sampled.Clear();
            if (pending.Count == 0) return;
            // Capture both attacks before any cancellation or KO notification.
            int applied = 0, knockouts = 0;
            for (int i = 0; i < pending.Count; i++)
            {
                var hit = pending[i];
                if (hit.Victim == null || !hit.Victim.ApplyHit(hit)) continue;
                applied |= 1 << i;
                if (!hit.Victim.Alive) knockouts |= 1 << i;
            }
            for (int i = 0; i < pending.Count; i++)
            {
                var hit = pending[i];
                if ((applied & (1 << i)) == 0 || hit.Victim == null || hit.Attacker == null) continue;
                ContactResolved?.Invoke(hit.Contact);
                HitResolved?.Invoke(hit);
                hit.Victim.PublishHit(hit, (knockouts & (1 << i)) != 0);
            }
            pending.Clear();
        }
        private void OnDisable() { Clear(); SetDashFighters(null, null); }
    }
}
