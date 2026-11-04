using System.Collections.Generic;
using UnityEngine;

namespace StickFighter
{
    public sealed class GameFeedback : MonoBehaviour
    {
        private static readonly string[] CueNames =
        {
            "select", "back", "confirm", "error", "frame", "play", "save", "equip",
            "jump", "land", "swing", "hit", "dummy", "victory", "defeat"
        };
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> lastCue = new Dictionary<string, float>();
        private readonly Dictionary<GameObject, Tint> tints = new Dictionary<GameObject, Tint>();
        private readonly AudioSource[] voices = new AudioSource[8];
        private readonly float[] voiceGains = new float[8];
        private readonly Effect[] effects = new Effect[8];
        private AudioSource musicSource;
        private AudioClip menuMusic;
        private AudioClip battleMusic;
        private Camera worldCamera;
        private Material effectMaterial;
        private bool initialized;
        private bool gameplay;
        private bool paused;
        private bool focusLost;
        private bool applicationPaused;
        private bool musicNeedsStart;
        private bool muted;
        private bool shake;
        private bool reducedMotion = true;
        private bool highStep;
        private float master = 0.8f;
        private float music = 0.55f;
        private float sfx = 0.75f;
        private float musicGain;
        private float shakeRemaining;
        private Vector3 cameraOffset;
        private int nextEffect;

        public float Master { get => master; set { master = CleanVolume(value); SavePreferences(); } }
        public float Music { get => music; set { music = CleanVolume(value); SavePreferences(); } }
        public float Sfx { get => sfx; set { sfx = CleanVolume(value); SavePreferences(); } }
        public bool Muted { get => muted; set { muted = value; SavePreferences(); } }
        public bool Shake
        {
            get => shake;
            set
            {
                shake = value;
                if (!value) RestoreCamera();
                SavePreferences();
            }
        }
        public bool ReducedMotion
        {
            get => reducedMotion;
            set
            {
                reducedMotion = value;
                if (value)
                {
                    RestoreCamera();
                    foreach (var effect in effects) if (effect != null) effect.animate = false;
                }
                SavePreferences();
            }
        }

        private bool Background => focusLost || applicationPaused;
        private bool Suspended => paused || Background;

        public void Initialize(Camera camera)
        {
            if (initialized) return;
            initialized = true;
            worldCamera = camera;
            master = CleanVolume(PlayerPrefs.GetFloat("StickFighter.Audio.Master", 0.8f));
            music = CleanVolume(PlayerPrefs.GetFloat("StickFighter.Audio.Music", 0.55f));
            sfx = CleanVolume(PlayerPrefs.GetFloat("StickFighter.Audio.Sfx", 0.75f));
            muted = PlayerPrefs.GetInt("StickFighter.Audio.Muted", 0) != 0;
            shake = PlayerPrefs.GetInt("StickFighter.Comfort.Shake", 0) != 0;
            reducedMotion = PlayerPrefs.GetInt("StickFighter.Comfort.ReducedMotion", 1) != 0;
            foreach (string cue in CueNames)
                clips.Add(cue, Resources.Load<AudioClip>("StickFighterAudio/" + cue));
            menuMusic = Resources.Load<AudioClip>("StickFighterAudio/menu_loop");
            battleMusic = Resources.Load<AudioClip>("StickFighterAudio/battle_loop");
            musicSource = NewSource("Music");
            musicSource.loop = true;
            musicSource.volume = 0f;
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = NewSource("SFX " + i);
                voiceGains[i] = 0.25f;
            }
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                effectMaterial = new Material(shader);
                for (int i = 0; i < effects.Length; i++)
                {
                    var effect = new GameObject("Feedback " + i).AddComponent<LineRenderer>();
                    effect.transform.SetParent(transform, false);
                    effect.sharedMaterial = effectMaterial;
                    effect.useWorldSpace = true;
                    effect.sortingOrder = 50;
                    effect.numCapVertices = 2;
                    effect.enabled = false;
                    effects[i] = new Effect { line = effect };
                }
            }
            else Debug.LogWarning("Stick Fighter feedback shader missing; audio remains available.", this);
            foreach (var pair in clips)
                if (pair.Value == null) Debug.LogWarning("Missing feedback clip: " + pair.Key, this);
            Debug.Assert(voices.Length == 8 && effects.Length == 8 && clips.Count == CueNames.Length && clips.Count <= 16,
                "Feedback allocations must stay bounded.", this);
        }

        public void SetContext(bool isGameplay)
        {
            gameplay = isGameplay;
            ClearEffects();
        }

        public void Cue(string cue, Vector2 worldPosition = default)
        {
            if (!initialized || cue == null) return;
            string clipName;
            switch (cue)
            {
                case "step": clipName = "land"; break;
                case "ready": clipName = "confirm"; break;
                case "kickswing": clipName = "swing"; break;
                case "stronghit": clipName = "hit"; break;
                case "hurt": clipName = "error"; break;
                default: clipName = cue; break;
            }
            bool knockout = cue == "ko";
            // KO keeps its visual cue without loading or playing the stretched knockout sound.
            if (!clips.TryGetValue(clipName, out var clip) && !knockout) return;
            bool combatCue = cue == "jump" || cue == "land" || cue == "swing" || cue == "hit"
                || cue == "dummy" || cue == "ko" || cue == "step" || cue == "kickswing"
                || cue == "stronghit" || cue == "hurt";
            if (Background || combatCue && (!gameplay || paused)) return;
            float cooldown = cue == "step" ? 0.22f : cue == "hurt" ? 0.18f : cue == "frame" ? 0.12f
                : cue == "hit" || cue == "dummy" || cue == "stronghit" ? 0.08f : 0.045f;
            if (lastCue.TryGetValue(cue, out float last) && Time.unscaledTime - last < cooldown) return;
            lastCue[cue] = Time.unscaledTime;
            if (!knockout && !muted && clip != null)
            {
                for (int i = 0; i < voices.Length; i++)
                {
                    var voice = voices[i];
                    if (voice.isPlaying) continue;
                    voice.clip = clip;
                    highStep = cue == "step" ? !highStep : highStep;
                    voice.pitch = cue == "step" ? highStep ? 1.04f : 0.96f
                        : cue == "stronghit" ? .78f : cue == "hit" || cue == "dummy" ? .88f
                        : cue == "swing" || cue == "kickswing" ? 1.08f : cue == "hurt" ? 1.2f : 1f;
                    voiceGains[i] = cue == "step" ? 0.12f : 0.25f;
                    voice.volume = master * sfx * voiceGains[i];
                    voice.Play();
                    break;
                }
            }
            if (cue == "hit" || cue == "dummy" || cue == "stronghit" || cue == "ko")
            {
                SpawnEffect(worldPosition, false, cue == "ko" ? .34f : .18f);
                if (shake && !reducedMotion) shakeRemaining = 0.12f;
            }
            else if (cue == "land" || cue == "jump") SpawnEffect(worldPosition, true, 0.3f);
            else if ((cue == "swing" || cue == "kickswing") && !reducedMotion)
                SpawnEffect(worldPosition, true, 0.14f);
        }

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

        public void SetPaused(bool value)
        {
            paused = value;
            ApplySuspension();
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

        private AudioSource NewSource(string label)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.priority = label == "Music" ? 100 : 128;
            return source;
        }

        private void Update()
        {
            if (!initialized) return;
            AudioClip desired = gameplay ? battleMusic : menuMusic;
            float target = musicSource.clip == desired && !muted ? master * music * 0.65f : 0f;
            musicGain = Mathf.MoveTowards(musicGain, target, Time.unscaledDeltaTime * 0.8f);
            musicSource.volume = musicGain;
            if (musicSource.clip != desired && musicGain <= 0.001f)
            {
                musicSource.Stop();
                musicSource.clip = desired;
                musicNeedsStart = desired != null;
                if (!Suspended && musicNeedsStart)
                {
                    musicSource.Play();
                    musicNeedsStart = false;
                }
            }
            for (int i = 0; i < voices.Length; i++)
                voices[i].volume = muted ? 0f : master * sfx * voiceGains[i];
            if (Suspended) return;
            foreach (var effect in effects)
            {
                if (effect == null || effect.remaining <= 0f) continue;
                effect.remaining -= Time.unscaledDeltaTime;
                float progress = 1f - Mathf.Clamp01(effect.remaining / effect.duration);
                effect.line.enabled = effect.remaining > 0f;
                DrawEffect(effect, progress);
            }
            foreach (var tint in tints.Values)
            {
                if (tint.remaining <= 0f) continue;
                tint.remaining -= Time.unscaledDeltaTime;
                if (tint.remaining <= 0f) RestoreTint(tint);
            }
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

        private void SpawnEffect(Vector2 position, bool puff, float duration)
        {
            var effect = effects[nextEffect];
            nextEffect = (nextEffect + 1) % effects.Length;
            if (effect == null) return;
            effect.position = position;
            effect.puff = puff;
            effect.animate = !reducedMotion;
            effect.duration = duration;
            effect.remaining = duration;
            effect.line.positionCount = puff ? 13 : 25;
            effect.line.enabled = true;
            DrawEffect(effect, 0f);
        }

        private static void DrawEffect(Effect effect, float progress)
        {
            var color = effect.puff ? new Color(0.92f, 0.99f, 1f) : new Color(1f, 0.91f, 0.23f);
            color.a = 1f - progress;
            effect.line.startColor = color;
            effect.line.endColor = color;
            effect.line.startWidth = effect.line.endWidth = Mathf.Lerp(0.055f, 0.01f, progress);
            for (int i = 0; i < effect.line.positionCount; i++)
            {
                float angle = effect.puff ? Mathf.PI * i / 12f : Mathf.PI * 2f * i / 24f;
                float movement = effect.animate ? progress : 0f;
                float radius = (effect.puff || i % 2 == 0 ? 0.24f : 0.055f) * (1f + movement * 1.5f);
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * (effect.puff ? 0.4f : 1f)) * radius;
                effect.line.SetPosition(i, new Vector3(effect.position.x + offset.x,
                    effect.position.y + offset.y + movement * 0.15f, -1f));
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            focusLost = !hasFocus;
            ApplySuspension();
            if (!hasFocus && initialized) PlayerPrefs.Save();
        }

        private void OnApplicationPause(bool value)
        {
            applicationPaused = value;
            ApplySuspension();
            if (value && initialized) PlayerPrefs.Save();
        }

        private void ApplySuspension()
        {
            if (!initialized) return;
            if (Suspended)
            {
                musicSource.Pause();
                foreach (var voice in voices) voice.Stop();
                RestoreCamera();
            }
            else if (musicSource.clip != null)
            {
                if (musicNeedsStart)
                {
                    musicSource.Play();
                    musicNeedsStart = false;
                }
                else musicSource.UnPause();
            }
        }

        private void RestoreCamera()
        {
            if (worldCamera != null) worldCamera.transform.position -= cameraOffset;
            cameraOffset = Vector3.zero;
            shakeRemaining = 0f;
        }

        private void SavePreferences()
        {
            PlayerPrefs.SetFloat("StickFighter.Audio.Master", master);
            PlayerPrefs.SetFloat("StickFighter.Audio.Music", music);
            PlayerPrefs.SetFloat("StickFighter.Audio.Sfx", sfx);
            PlayerPrefs.SetInt("StickFighter.Audio.Muted", muted ? 1 : 0);
            PlayerPrefs.SetInt("StickFighter.Comfort.Shake", shake ? 1 : 0);
            PlayerPrefs.SetInt("StickFighter.Comfort.ReducedMotion", reducedMotion ? 1 : 0);
            if (musicSource != null) musicSource.mute = muted;
            for (int i = 0; i < voices.Length; i++)
                if (voices[i] != null) voices[i].volume = muted ? 0f : master * sfx * voiceGains[i];
        }

        private static float CleanVolume(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : Mathf.Clamp01(value);
        }

        private static void RestoreTint(Tint tint)
        {
            for (int i = 0; i < tint.renderers.Length; i++)
                if (tint.renderers[i] != null) tint.renderers[i].color = tint.colors[i];
            tint.remaining = 0f;
        }

        private void OnDisable()
        {
            if (musicSource != null) musicSource.Stop();
            ClearEffects();
            if (initialized) PlayerPrefs.Save();
        }

        private void OnEnable()
        {
            if (!initialized || musicSource.clip == null) return;
            musicNeedsStart = true;
            ApplySuspension();
        }

        private void OnDestroy()
        {
            if (effectMaterial != null) Destroy(effectMaterial);
        }

        private sealed class Effect
        {
            public LineRenderer line;
            public Vector2 position;
            public bool puff;
            public bool animate;
            public float duration;
            public float remaining;
        }

        private sealed class Tint
        {
            public SpriteRenderer[] renderers;
            public Color[] colors;
            public float remaining;
        }
    }
}
