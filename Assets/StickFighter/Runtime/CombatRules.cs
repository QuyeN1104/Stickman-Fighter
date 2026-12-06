using System.Collections.Generic;

namespace StickFighter
{
    // One opponent, two strike points, and bounded hits per limb in each move.
    public sealed class LimbStrikeContacts
    {
        private const int MaxHitsPerLimb = 3;
        private struct Strike
        {
            public int Hits;
            public bool Withdrawn;
            public float HitTime;
            public UnityEngine.Vector2 HitPose;
        }

        private readonly Strike[] limbs = new Strike[2];
        private int victim;

        public void Reset()
        {
            System.Array.Clear(limbs, 0, limbs.Length);
            victim = 0;
        }

        public bool Resolve(int victimId, int limb, bool touching, UnityEngine.Vector2 localPoint,
            float elapsed, float limbSpeed, bool authored)
        {
            if ((uint)limb >= limbs.Length) return false;
            if (victim != victimId)
            {
                Reset();
                victim = victimId;
            }
            ref Strike strike = ref limbs[limb];
            if (!touching)
            {
                if (authored && strike.Hits > 0 && elapsed - strike.HitTime >= .075f
                    && (localPoint - strike.HitPose).sqrMagnitude >= .18f * .18f)
                    strike.Withdrawn = true;
                return false;
            }
            if (strike.Hits >= MaxHitsPerLimb || strike.Hits > 0 && (!authored || !strike.Withdrawn)
                || authored && !(limbSpeed >= .25f)) return false;
            strike.Hits++;
            strike.Withdrawn = false;
            strike.HitTime = elapsed;
            strike.HitPose = localPoint;
            return true;
        }
    }

    public sealed class AttackContacts
    {
        private readonly HashSet<int> victims = new HashSet<int>();
        public void Reset() { victims.Clear(); }

        public bool ResolveContact(int victimId, bool attackerAlive, bool victimAlive, bool executing,
            bool correctLimb, bool touching)
        {
            if (!attackerAlive || !victimAlive || !executing || !correctLimb || !touching) return false;
            return victims.Add(victimId);
        }

        public bool Resolve(int victimId, bool attackerAlive, bool victimAlive, bool active,
            bool correctLimb, float distance, float maxRange)
        {
            if (!attackerAlive || !victimAlive || !active || !correctLimb
                || float.IsNaN(distance) || float.IsInfinity(distance) || float.IsNaN(maxRange)
                || float.IsInfinity(maxRange) || maxRange < 0f || distance < 0f || distance > maxRange)
                return false;
            return ResolveContact(victimId, attackerAlive, victimAlive, active, correctLimb, true);
        }
    }
}
