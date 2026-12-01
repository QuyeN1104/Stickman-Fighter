using System.Collections.Generic;
using UnityEngine;

namespace StickFighter
{
    public sealed partial class GameFeedback : MonoBehaviour
    {
        private static readonly string[] CueNames =
        {
            "select", "back", "confirm", "error", "frame", "play", "save", "equip",
            "jump", "land", "swing", "hit", "dummy", "victory", "defeat", "dash", "block", "ko",
            "stronghit", "strongpunch"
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
            Debug.Assert(voices.Length == 8 && effects.Length == 8 && clips.Count == CueNames.Length && clips.Count <= 20,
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
            if (cue == "dash" || cue == "dash_end")
            {
                if (!gameplay || Suspended) return;
                SpawnEffect(worldPosition, cue == "dash" ? EffectShape.DashOut : EffectShape.DashIn, .19f);
                if (cue == "dash_end") return;
            }
            string clipName;
            switch (cue)
            {
                case "step": clipName = "land"; break;
                case "ready": clipName = "confirm"; break;
                case "kickswing": clipName = "swing"; break;
                case "hurt": clipName = "error"; break;
                default: clipName = cue; break;
            }
            if (!clips.TryGetValue(clipName, out var clip)) return;
            bool impactCue = cue == "hit" || cue == "dummy" || cue == "stronghit" || cue == "strongpunch" || cue == "block";
            bool combatCue = impactCue || cue == "jump" || cue == "land" || cue == "swing" || cue == "ko"
                || cue == "step" || cue == "kickswing" || cue == "hurt" || cue == "dash";
            if (Background || combatCue && (!gameplay || paused)) return;
            float cooldown = cue == "step" ? 0.22f : cue == "hurt" ? 0.18f : cue == "frame" ? 0.12f
                : impactCue ? 0.08f : 0.045f;
            if (lastCue.TryGetValue(cue, out float last) && Time.unscaledTime - last < cooldown) return;
            lastCue[cue] = Time.unscaledTime;
            if (!muted && clip != null)
            {
                for (int i = 0; i < voices.Length; i++)
                {
                    var voice = voices[i];
                    if (voice.isPlaying) continue;
                    voice.clip = clip;
                    highStep = cue == "step" ? !highStep : highStep;
                    voice.pitch = cue == "step" ? highStep ? 1.04f : 0.96f
                        : cue == "dummy" ? .88f : cue == "kickswing" ? .94f
                        : cue == "swing" ? 1.08f : cue == "hurt" ? 1.2f : 1f;
                    voiceGains[i] = cue == "step" ? 0.12f : combatCue ? 0.30f : 0.25f;
                    voice.volume = master * sfx * voiceGains[i];
                    voice.Play();
                    break;
                }
            }
            if (impactCue || cue == "ko")
            {
                SpawnEffect(worldPosition, EffectShape.Impact, cue == "ko" ? .34f : .18f);
                if (shake && !reducedMotion) shakeRemaining = 0.12f;
            }
            else if (cue == "land" || cue == "jump") SpawnEffect(worldPosition, EffectShape.Puff, 0.3f);
            else if ((cue == "swing" || cue == "kickswing") && !reducedMotion)
                SpawnEffect(worldPosition, EffectShape.Puff, 0.14f);
        }

        public void SetPaused(bool value)
        {
            paused = value;
            ApplySuspension();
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
    }
}
