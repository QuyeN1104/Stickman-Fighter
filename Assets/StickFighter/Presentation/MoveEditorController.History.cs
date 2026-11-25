using System;
using UnityEngine;

namespace StickFighter
{
    public sealed partial class MoveEditorController
    {
        private void BeginEdit()
        {
            if (editing || move == null) return;
            beforeEdit = JsonUtility.ToJson(move); editing = true;
        }

        private void EndEdit()
        {
            if (ikTarget != null) ikTarget.gameObject.SetActive(false);
            if (!editing || move == null) return;
            editing = false;
            if (beforeEdit == JsonUtility.ToJson(move)) return;
            undo.Add(beforeEdit);
            if (undo.Count > 32) undo.RemoveAt(0);
            redo.Clear();
            Debug.Assert(MoveValidator.Validate(move, allowLegacyFrames: true) == null, "Editor changes must preserve a valid move snapshot.");
            Feedback?.Invoke("frame");
        }

        private void Change(Action action)
        {
            if (move == null) return;
            EndEdit(); BeginEdit(); action(); EndEdit(); SelectFrame(Mathf.Clamp(frame, 0, times.Count - 1));
        }

        private void Undo()
        {
            EndEdit();
            if (undo.Count == 0) return;
            redo.Add(JsonUtility.ToJson(move));
            Restore(undo[undo.Count - 1]); undo.RemoveAt(undo.Count - 1);
        }

        private void Redo()
        {
            EndEdit();
            if (redo.Count == 0) return;
            undo.Add(JsonUtility.ToJson(move));
            Restore(redo[redo.Count - 1]); redo.RemoveAt(redo.Count - 1);
        }

        private void Restore(string json)
        {
            var candidate = JsonUtility.FromJson<MoveDefinition>(json);
            var candidateTimes = SynchronizeFrames(candidate);
            move = candidate;
            times.Clear(); times.AddRange(candidateTimes);
            SelectFrame(Mathf.Clamp(frame, 0, times.Count - 1));
            Feedback?.Invoke("frame");
        }
    }
}
