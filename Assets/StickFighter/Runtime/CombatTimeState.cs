using System;

namespace StickFighter
{
    public sealed class CombatTimeState
    {
        public bool Paused { get; set; }
        public bool Knockout { get; private set; }
        public float Age { get; private set; }
        private bool impact;
        public bool RevealKnockout => Knockout && Age >= 1.05f;
        public bool RoundFinished => Knockout && Age >= 1.6f;
        public float Scale
        {
            get
            {
                if (Paused) return 0f;
                if (Knockout) return Age < .3f ? .22f : Lerp(.22f, 1f, (Age - .3f) / .55f);
                if (impact) return Age < .07f ? .18f : Lerp(.18f, 1f, (Age - .07f) / .14f);
                return 1f;
            }
        }
        public void Hit()
        {
            if (Knockout || Paused) return;
            impact = true; Age = 0f;
        }
        public void BeginKnockout()
        {
            if (Knockout) return;
            Knockout = true; impact = false; Age = 0f;
        }
        public void Advance(float seconds)
        {
            if (Paused || float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f) return;
            if (!impact && !Knockout) return;
            Age = Math.Min(10f, Age + seconds);
            if (!Knockout && Age >= .21f) { impact = false; Age = 0f; }
        }
        public void Reset() { Paused = Knockout = impact = false; Age = 0f; }
        private static float Lerp(float a, float b, float t) => a + (b - a) * Math.Max(0f, Math.Min(1f, t));
    }
}
