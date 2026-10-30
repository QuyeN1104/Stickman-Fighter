// Opt-in Play Mode check; preserves the user's existing audio preferences.
var feedback = UnityEngine.Object.FindFirstObjectByType<StickFighter.GameFeedback>();
if (!UnityEditor.EditorApplication.isPlaying || feedback == null) throw new Exception("An owned offline Play session is required.");
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
object Read(string name) => feedback.GetType().GetField(name, flags).GetValue(feedback);
void Write(string name, object value) => feedback.GetType().GetField(name, flags).SetValue(feedback, value);
void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
var keys = new[] { "StickFighter.Audio.Master", "StickFighter.Audio.Music", "StickFighter.Audio.Sfx", "StickFighter.Audio.Muted", "StickFighter.Comfort.Shake", "StickFighter.Comfort.ReducedMotion" };
var existed = keys.Select(PlayerPrefs.HasKey).ToArray();
var floats = keys.Take(3).Select(key => PlayerPrefs.GetFloat(key)).ToArray();
var integers = keys.Skip(3).Select(key => PlayerPrefs.GetInt(key)).ToArray();
var fields = new[] { "master", "music", "sfx", "muted", "shake", "reducedMotion", "focusLost", "applicationPaused", "paused", "gameplay" };
var previous = fields.Select(Read).ToArray();
var voices = (AudioSource[])Read("voices");
var musicSource = (AudioSource)Read("musicSource");
try
{
    Write("focusLost", false); Write("applicationPaused", false);
    feedback.SetContext(true); feedback.SetPaused(false); feedback.ClearEffects();
    feedback.Master = float.NaN;
    Require(feedback.Master == 0, "Nonfinite volume was not sanitized");
    feedback.Master = .6f; feedback.Music = .4f; feedback.Sfx = .7f;
    Require(PlayerPrefs.GetFloat(keys[0]) == .6f && PlayerPrefs.GetFloat(keys[1]) == .4f && PlayerPrefs.GetFloat(keys[2]) == .7f, "Mix settings were not stored");
    feedback.Muted = true;
    feedback.Cue("hit", Vector2.zero);
    Require(voices.All(voice => voice.volume == 0 && !voice.isPlaying) && musicSource.mute, "Mute did not apply immediately");
    Require(feedback.GetComponentsInChildren<LineRenderer>().Any(line => line.enabled), "Muted contact lost visual feedback");
    feedback.ClearEffects(); feedback.Muted = false;
    feedback.Cue("confirm");
    Require(voices.Any(voice => voice.isPlaying), "Unmuted cue did not start a source");
    feedback.ClearEffects(); feedback.SetPaused(true); feedback.Cue("hit", Vector2.zero);
    Require(voices.All(voice => !voice.isPlaying), "Paused gameplay played a hit");
    Require(feedback.GetComponentsInChildren<LineRenderer>().All(line => !line.enabled), "Paused gameplay created a hit effect");
    feedback.SetPaused(false);
    for (int i = 0; i < 40; i++) feedback.Cue("stronghit", Vector2.zero);
    Require(feedback.GetComponentsInChildren<AudioSource>().Length == 9 && feedback.GetComponentsInChildren<LineRenderer>().Length == 8, "Repeated hits grew feedback pools");
    feedback.Shake = false;
    Require((Vector3)Read("cameraOffset") == Vector3.zero, "Shake-off retained an offset");
    feedback.ClearEffects();
    Require(voices.All(voice => !voice.isPlaying) && feedback.GetComponentsInChildren<LineRenderer>().All(line => !line.enabled), "Cleanup left feedback active");
    return "PASS: volume bounds/storage, mute with visible feedback, cue playback, paused-hit suppression, bounded pools, shake-off and cleanup. Listening quality not assessed.";
}
finally
{
    feedback.ClearEffects();
    for (int i = 0; i < fields.Length; i++) Write(fields[i], previous[i]);
    for (int i = 0; i < keys.Length; i++)
    {
        if (!existed[i]) PlayerPrefs.DeleteKey(keys[i]);
        else if (i < 3) PlayerPrefs.SetFloat(keys[i], floats[i]);
        else PlayerPrefs.SetInt(keys[i], integers[i - 3]);
    }
    musicSource.mute = feedback.Muted;
    feedback.SetPaused((bool)previous[8]);
    PlayerPrefs.Save();
}
