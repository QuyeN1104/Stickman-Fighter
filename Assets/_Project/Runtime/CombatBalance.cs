using UnityEngine;

namespace StickCombat
{
    public sealed class CombatBalance
    {
        public Vector2 CenterOfMass { get; private set; }
        public Vector2 Velocity { get; private set; }
        public float Mass { get; private set; }
        public float SupportMin { get; private set; }
        public float SupportMax { get; private set; }
        public float GroundHeight { get; private set; }
        public bool Supported { get; private set; }
        public float CaptureX { get; private set; }

        public void Sense(CombatFighter fighter)
        {
            CenterOfMass = Velocity = Vector2.zero;
            Mass = 0;
            foreach (var part in fighter.parts)
            {
                Mass += part.body.mass;
                CenterOfMass += part.body.worldCenterOfMass * part.body.mass;
                Velocity += part.body.linearVelocity * part.body.mass;
            }
            CenterOfMass /= Mass;
            Velocity /= Mass;
            SupportMin = float.PositiveInfinity;
            SupportMax = float.NegativeInfinity;
            float height = 0;
            int contacts = 0;
            for (int leg = 0; leg < 2; leg++)
            {
                var foot = fighter.parts[11 + leg];
                foot.SampleGround();
                if (!foot.grounded) continue;
                SupportMin = Mathf.Min(SupportMin, foot.supportMin);
                SupportMax = Mathf.Max(SupportMax, foot.supportMax);
                height += foot.groundHeight;
                contacts++;
            }
            Supported = contacts > 0;
            if (Supported) GroundHeight = height / contacts;
            // shortcut: capture-point prediction assumes a stationary floor and near-constant COM height.
            float omega = Mathf.Sqrt(Mathf.Abs(Physics2D.gravity.y) / Mathf.Max(0.3f, CenterOfMass.y - GroundHeight));
            CaptureX = CenterOfMass.x + Velocity.x / Mathf.Max(0.1f, omega);
        }

        public void Reset()
        {
            CenterOfMass = Velocity = Vector2.zero;
            Mass = GroundHeight = CaptureX = 0;
            SupportMin = float.PositiveInfinity;
            SupportMax = float.NegativeInfinity;
            Supported = false;
        }
    }
}
