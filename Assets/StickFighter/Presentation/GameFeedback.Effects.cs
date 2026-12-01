using System.Collections.Generic;
using UnityEngine;

namespace StickFighter
{
    public sealed partial class GameFeedback
    {
        public void Flash(PhysicalFighter victim)
        {
            if (victim != null) Flash(victim.gameObject);
        }

        public void Flash(GameObject victim)
        {
            if (!initialized || !gameplay || Suspended || victim == null) return;
            if (!tints.TryGetValue(victim, out var tint))
            {
                if (tints.Count >= 2) return;
                var renderers = victim.GetComponentsInChildren<SpriteRenderer>();
                tint = new Tint { renderers = renderers, colors = new Color[renderers.Length] };
                for (int i = 0; i < renderers.Length; i++) tint.colors[i] = renderers[i].color;
                tints.Add(victim, tint);
            }
            tint.remaining = .065f;
            foreach (var renderer in tint.renderers)
                if (renderer != null) renderer.color = new Color(1f, 0.91f, 0.55f, renderer.color.a);
        }

        public void ClearEffects()
        {
            foreach (var effect in effects)
            {
                if (effect == null) continue;
                effect.remaining = 0f;
                effect.line.enabled = false;
            }
            lastCue.Clear();
            foreach (var voice in voices) if (voice != null) voice.Stop();
            foreach (var tint in tints.Values) RestoreTint(tint);
            tints.Clear();
            RestoreCamera();
        }

        private void LateUpdate()
        {
            if (worldCamera == null) return;
            worldCamera.transform.position -= cameraOffset;
            cameraOffset = Vector3.zero;
            if (!Suspended && shake && !reducedMotion && shakeRemaining > 0f)
            {
                shakeRemaining -= Time.unscaledDeltaTime;
                cameraOffset = new Vector3(Mathf.Sin(Time.unscaledTime * 103f), Mathf.Sin(Time.unscaledTime * 137f), 0f)
                    * (0.025f * Mathf.Clamp01(shakeRemaining / 0.12f));
                worldCamera.transform.position += cameraOffset;
            }
        }

        private void SpawnEffect(Vector2 position, EffectShape shape, float duration)
        {
            var effect = effects[nextEffect];
            nextEffect = (nextEffect + 1) % effects.Length;
            if (effect == null) return;
            effect.position = position;
            effect.shape = shape;
            effect.animate = !reducedMotion;
            effect.duration = duration;
            effect.remaining = duration;
            effect.line.positionCount = shape == EffectShape.Puff ? 13 : 25;
            effect.line.enabled = true;
            DrawEffect(effect, 0f);
        }

        private static void DrawEffect(Effect effect, float progress)
        {
            if (effect.shape == EffectShape.DashOut || effect.shape == EffectShape.DashIn)
            {
                DrawDashRing(effect, progress);
                return;
            }
            bool puff = effect.shape == EffectShape.Puff;
            var color = puff ? new Color(0.92f, 0.99f, 1f) : new Color(1f, 0.91f, 0.23f);
            color.a = 1f - progress;
            effect.line.startColor = color;
            effect.line.endColor = color;
            effect.line.startWidth = effect.line.endWidth = Mathf.Lerp(0.055f, 0.01f, progress);
            for (int i = 0; i < effect.line.positionCount; i++)
            {
                float angle = puff ? Mathf.PI * i / 12f : Mathf.PI * 2f * i / 24f;
                float movement = effect.animate ? progress : 0f;
                float radius = (puff || i % 2 == 0 ? 0.24f : 0.055f) * (1f + movement * 1.5f);
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * (puff ? 0.4f : 1f)) * radius;
                effect.line.SetPosition(i, new Vector3(effect.position.x + offset.x,
                    effect.position.y + offset.y + movement * 0.15f, -1f));
            }
        }

        private static void DrawDashRing(Effect effect, float progress)
        {
            float movement = Mathf.SmoothStep(0f, 1f, progress);
            if (effect.shape == EffectShape.DashOut) movement = 1f - movement;
            float width = effect.animate ? Mathf.Lerp(.12f, .52f, movement) : .34f;
            float height = effect.animate ? Mathf.Lerp(.57f, 1.22f, movement) : .9f;
            var glow = new Color(.45f, .94f, 1f, .82f * (1f - progress));
            effect.line.startColor = effect.line.endColor = glow;
            effect.line.startWidth = effect.line.endWidth = Mathf.Lerp(.085f, .018f, progress);
            for (int i = 0; i < effect.line.positionCount; i++)
            {
                float angle = Mathf.PI * 2f * i / (effect.line.positionCount - 1);
                effect.line.SetPosition(i, new Vector3(effect.position.x + Mathf.Cos(angle) * width,
                    effect.position.y + Mathf.Sin(angle) * height, -1f));
            }
        }

        private void RestoreCamera()
        {
            if (worldCamera != null) worldCamera.transform.position -= cameraOffset;
            cameraOffset = Vector3.zero;
            shakeRemaining = 0f;
        }

        private static void RestoreTint(Tint tint)
        {
            for (int i = 0; i < tint.renderers.Length; i++)
                if (tint.renderers[i] != null) tint.renderers[i].color = tint.colors[i];
            tint.remaining = 0f;
        }

        private sealed class Effect
        {
            public LineRenderer line;
            public Vector2 position;
            public EffectShape shape;
            public bool animate;
            public float duration;
            public float remaining;
        }

        private enum EffectShape { Impact, Puff, DashOut, DashIn }

        private sealed class Tint
        {
            public SpriteRenderer[] renderers;
            public Color[] colors;
            public float remaining;
        }
    }
}
