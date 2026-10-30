using System.Collections.Generic;

namespace StickFighter
{
    public sealed class AttackContacts
    {
        private readonly HashSet<int> victims = new HashSet<int>();
        public void Reset() { victims.Clear(); }

        public bool Resolve(int victimId, bool attackerAlive, bool victimAlive, bool active,
            bool correctLimb, float distance, float maxRange)
        {
            if (!attackerAlive || !victimAlive || !active || !correctLimb
                || float.IsNaN(distance) || float.IsInfinity(distance) || float.IsNaN(maxRange)
                || float.IsInfinity(maxRange) || maxRange < 0f || distance < 0f || distance > maxRange)
                return false;
            return victims.Add(victimId);
        }
    }
}
