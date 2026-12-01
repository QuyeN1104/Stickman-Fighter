using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed partial class MoveEditorController
    {
        private static List<float> SynchronizeFrames(MoveDefinition definition)
        {
            var frameTimes = new List<float>();
            foreach (var track in definition.tracks)
                foreach (var key in track.keys)
                    if (!frameTimes.Contains(key.time)) frameTimes.Add(key.time);
            if (!frameTimes.Contains(definition.duration)) frameTimes.Add(definition.duration);
            frameTimes.Sort();
            if (frameTimes.Count > MoveValidator.LegacyKeysPerTrack)
                throw new ArgumentException("This move has too many independent keys for the Simple editor.");
            foreach (var track in definition.tracks)
                foreach (float time in frameTimes)
                    if (time < track.keys[track.keys.Count - 1].time && !track.keys.Exists(key => key.time == time))
                        throw new ArgumentException("Independent joint timelines require the Advanced editor, which is deferred.");
            var snapshot = MoveFactory.Clone(definition);
            definition.tracks.Clear();
            for (int joint = 0; joint < 12; joint++)
            {
                var track = new JointTrack { joint = (JointId)joint, keys = new List<PoseKey>() };
                foreach (float time in frameTimes)
                {
                    PoseInterpolation interpolation = PoseInterpolation.Smooth;
                    var source = snapshot.tracks.Find(item => item.joint == (JointId)joint);
                    if (source != null)
                        foreach (var key in source.keys)
                            if (key.time <= time) interpolation = key.interpolation;
                    track.keys.Add(new PoseKey { time = time, angle = MoveEvaluator.Sample(snapshot, (JointId)joint, time), interpolation = interpolation });
                }
                definition.tracks.Add(track);
            }
            return frameTimes;
        }

        private void AddFrame()
        {
            if (move == null || times.Count >= MoveValidator.MaxFrames)
            { if (hintLabel != null) hintLabel.text = "A move supports at most 20 frames."; return; }
            Change(() =>
            {
                int insertion = Mathf.Min(frame + 1, times.Count - 1);
                float time = (times[insertion - 1] + times[insertion]) * .5f;
                if (time - times[insertion - 1] < .01f) return;
                foreach (var track in move.tracks)
                {
                    PoseKey source = track.keys[frame];
                    track.keys.Insert(insertion, new PoseKey { time = time, angle = source.angle, interpolation = source.interpolation });
                }
                times.Insert(insertion, time); frame = insertion;
            });
        }

        private void CopyPose()
        {
            if (move == null) return;
            copiedPose = new float[12]; copiedTime = times[frame];
            for (int i = 0; i < 12; i++) copiedPose[i] = move.tracks[i].keys[frame].angle;
            hintLabel.text = "Pose copied. Select another frame and choose Paste.";
            Feedback?.Invoke("confirm");
        }

        private void PastePose()
        {
            if (copiedPose == null || copiedTime < 0) return;
            Change(() => { for (int i = 0; i < 12; i++) SetAngle((JointId)i, copiedPose[i]); });
        }

        private void DeleteFrame()
        {
            if (move == null || times.Count <= 2 || frame == 0 || frame == times.Count - 1)
            { hintLabel.text = "Keep the first and final poses; delete a middle pose."; return; }
            Change(() => { foreach (var track in move.tracks) track.keys.RemoveAt(frame); times.RemoveAt(frame); frame--; });
        }

        private void CycleInterpolation()
        {
            Change(() =>
            {
                PoseInterpolation next = (PoseInterpolation)(((int)move.tracks[0].keys[frame].interpolation + 1) % 3);
                foreach (var track in move.tracks) track.keys[frame].interpolation = next;
            });
        }

        private void SelectFrame(int index, bool userAction = false)
        {
            if (move == null || times.Count == 0) return;
            EndEdit(); playing = false; frame = Mathf.Clamp(index, 0, times.Count - 1); playTime = times[frame];
            firstFrame = Mathf.Clamp(frame - 2, 0, Mathf.Max(0, times.Count - 5));
            Draw(playTime); RefreshFrames(); RefreshInspector();
            if (userAction) Feedback?.Invoke("frame");
        }

        private void RefreshFrames()
        {
            var sample = new float[12]; var pose = new Vector2[11];
            for (int slot = 0; slot < frameButtons.Length; slot++)
            {
                int index = firstFrame + slot;
                frameButtons[slot].transform.parent.gameObject.SetActive(index < times.Count);
                frameCaptions[slot].gameObject.SetActive(index < times.Count);
                if (index >= times.Count) continue;
                for (int i = 0; i < 12; i++) sample[i] = MoveEvaluator.Sample(move, (JointId)i, times[index]);
                MovePoseMath.Evaluate(sample, pose, proportions); thumbnails[slot].DrawWithProfile(pose, proportions);
                frameButtons[slot].transform.parent.Find("Selected Frame").gameObject.SetActive(index == frame);
                frameCaptions[slot].text = (index + 1) + "  ·  " + times[index].ToString("0.00", CultureInfo.InvariantCulture) + " s";
            }
        }

        private void MakeTimeInput(TextMeshProUGUI original)
        {
            var rect = new GameObject("Frame Hold Seconds", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(original.transform.parent, false);
            rect.anchorMin = original.rectTransform.anchorMin; rect.anchorMax = original.rectTransform.anchorMax;
            rect.pivot = original.rectTransform.pivot; rect.anchoredPosition = original.rectTransform.anchoredPosition; rect.sizeDelta = original.rectTransform.sizeDelta;
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = new Color32(234, 251, 252, 255);
            original.transform.SetParent(rect, false); original.rectTransform.anchorMin = Vector2.zero; original.rectTransform.anchorMax = Vector2.one;
            original.rectTransform.offsetMin = new Vector2(8, 0); original.rectTransform.offsetMax = new Vector2(-8, 0);
            timeInput = rect.gameObject.AddComponent<TMP_InputField>(); timeInput.textViewport = rect;
            timeInput.textComponent = original; timeInput.characterLimit = 5; timeInput.contentType = TMP_InputField.ContentType.DecimalNumber;
            timeInput.onEndEdit.AddListener(text =>
            {
                if (move == null || frame >= times.Count - 1) return;
                if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds) || float.IsNaN(seconds) || float.IsInfinity(seconds))
                { RefreshInspector(); return; }
                float oldHold = times[frame + 1] - times[frame];
                float requestedDuration = move.duration + Mathf.Max(.02f, seconds) - oldHold;
                float duration = Mathf.Clamp(requestedDuration,
                    MoveValidator.MinDuration, MoveValidator.MaxDuration);
                float difference = duration - move.duration;
                Change(() =>
                {
                    for (int i = frame + 1; i < times.Count; i++)
                    {
                        times[i] = i == times.Count - 1 ? duration : times[i] + difference;
                        foreach (var track in move.tracks) track.keys[i].time = times[i];
                    }
                    move.duration = duration;
                });
                if (requestedDuration > MoveValidator.MaxDuration) hintLabel.text = "A skill can last at most 0.50 s.";
            });
        }
    }
}
