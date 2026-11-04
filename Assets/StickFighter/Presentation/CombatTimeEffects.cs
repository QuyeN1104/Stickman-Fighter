using UnityEngine;

namespace StickFighter
{
    [DefaultExecutionOrder(-50)]
    public sealed class CombatTimeEffects : MonoBehaviour
    {
        private readonly CombatTimeState state = new CombatTimeState();
        private float fixedStep;
        public bool RevealKnockout => state.RevealKnockout;
        public bool RoundFinished => state.RoundFinished;
        public float Speed => state.Scale;
        private void Awake() { fixedStep = Time.fixedDeltaTime; }
        public void Hit() { state.Hit(); Apply(); }
        public void BeginKnockout() { state.BeginKnockout(); Apply(); }
        public void SetPaused(bool value) { state.Paused = value; Apply(); }
        public void ResetRound() { state.Reset(); Apply(); }
        private void Update() { state.Advance(Time.unscaledDeltaTime); Apply(); }
        private void Apply()
        {
            Time.timeScale = state.Scale;
            // Preserve contact resolution during slow motion; pause keeps a valid positive step.
            Time.fixedDeltaTime = Mathf.Max(.001f, fixedStep * (state.Scale > 0f ? state.Scale : 1f));
        }
        private void OnDisable()
        {
            Time.timeScale = 1f;
            if (fixedStep > 0f) Time.fixedDeltaTime = fixedStep;
        }
    }
}
