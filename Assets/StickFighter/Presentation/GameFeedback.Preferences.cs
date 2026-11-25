using UnityEngine;

namespace StickFighter
{
    public sealed partial class GameFeedback
    {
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
    }
}
