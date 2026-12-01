using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static StickFighter.MoveFileStorage;

namespace StickFighter
{
    public sealed partial class MoveStore
    {
        private readonly string directory;

        public MoveStore(string directory)
        {
            this.directory = Path.GetFullPath(directory ?? throw new ArgumentNullException(nameof(directory)));
        }

        public List<MoveDefinition> LoadAll(out string warning)
        {
            warning = null;
            var moves = new List<MoveDefinition>();
            try
            {
                if (!Directory.Exists(directory)) return moves;
                var ids = new SortedSet<string>(StringComparer.Ordinal);
                foreach (var path in Directory.EnumerateFiles(directory, "*.json*"))
                {
                    var filename = Path.GetFileName(path);
                    var id = filename.EndsWith(".json.bak", StringComparison.Ordinal)
                        ? filename.Substring(0, filename.Length - 9)
                        : filename.EndsWith(".json", StringComparison.Ordinal) ? filename.Substring(0, filename.Length - 5) : null;
                    if (MoveValidator.IsValidId(id) && !IsDeleted(id)) ids.Add(id);
                }
                foreach (var id in ids)
                {
                    if (moves.Count == MoveValidator.MaxMoves)
                    {
                        Append(ref warning, "The library limit is 50 moves; additional files were left untouched.");
                        break;
                    }
                    if (TryLoad(id, out var move, out var error)) moves.Add(move);
                    if (error != null) Append(ref warning, id + ": " + error);
                }
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                Append(ref warning, "The library could not be read: " + exception.Message);
            }
            return moves;
        }

        public bool TryLoad(string id, out MoveDefinition move, out string error)
        {
            move = null;
            if (!MoveValidator.IsValidId(id))
            {
                error = "The move ID is invalid.";
                return false;
            }
            if (IsDeleted(id)) { error = "This move was deleted."; return false; }
            var path = MovePath(id);
            if (ReadMove(path, id, out move, out error)) return true;
            var primaryError = error;
            if (ReadMove(path + ".bak", id, out move, out _))
            {
                error = "Loaded the previous valid backup. The original file was preserved. " + primaryError;
                return true;
            }
            error = primaryError;
            return false;
        }

        public bool Save(MoveDefinition move, out string error)
        {
            error = MoveValidator.Validate(move);
            if (error != null) return false;
            try
            {
                using (AcquireWriteLock()) return SaveValidated(move, false, out error);
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                error = "The move could not be saved: " + exception.Message;
                return false;
            }
        }

        private bool SaveValidated(MoveDefinition move, bool createOnly, out string error)
        {
            error = MoveValidator.Validate(move);
            if (error != null) return false;
            var path = MovePath(move.id);
            try
            {
                if (IsDeleted(move.id))
                { error = "This move was deleted. Create a new move or copy instead."; return false; }
                if (createOnly && (File.Exists(path) || File.Exists(path + ".bak")))
                { error = "The copy ID is already in use; nothing was overwritten."; return false; }
                MoveDefinition existing = null;
                if (File.Exists(path) && !ReadMove(path, move.id, out existing, out error))
                {
                    error = "The existing file is invalid and was preserved. Save a copy with a new ID. " + error;
                    return false;
                }
                if (existing == null && File.Exists(path + ".bak")) ReadMove(path + ".bak", move.id, out existing, out _);
                if (existing != null && existing.kind == MoveKind.Guard && move.kind != MoveKind.Guard)
                {
                    LoadGestureBindings(out var warning, out var guardIds);
                    if (warning != null)
                    { error = "Review the loadout before changing this guard's type. " + warning; return false; }
                    if (Array.Exists(guardIds, id => id == move.id))
                    { error = "Reassign this move's D guard slots before changing its type."; return false; }
                }
                if (!File.Exists(path) && !File.Exists(path + ".bak"))
                {
                    var count = 0;
                    if (Directory.Exists(directory))
                    {
                        var savedIds = new HashSet<string>(StringComparer.Ordinal);
                        foreach (var existingFile in Directory.EnumerateFiles(directory, "*.json*"))
                        {
                            string filename = Path.GetFileName(existingFile);
                            string id = filename.EndsWith(".json.bak", StringComparison.Ordinal) ? filename.Substring(0, filename.Length - 9)
                                : filename.EndsWith(".json", StringComparison.Ordinal) ? filename.Substring(0, filename.Length - 5) : null;
                            if (MoveValidator.IsValidId(id) && !IsDeleted(id)) savedIds.Add(id);
                        }
                        count = savedIds.Count;
                    }
                    if (count >= MoveValidator.MaxMoves)
                    {
                        error = "The library is full (50 moves).";
                        return false;
                    }
                }
                return WriteAtomic(directory, path, JsonUtility.ToJson(move, true), out error);
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                error = "The move could not be saved: " + exception.Message;
                return false;
            }
        }

        public bool Copy(MoveDefinition snapshot, string name, out MoveDefinition copy, out string error)
        {
            copy = null;
            error = ValidateSnapshot(snapshot);
            if (error != null) return false;
            try
            {
                using (AcquireWriteLock())
                {
                    if (!MatchSnapshot(snapshot, out var current, out error)) return false;
                    var candidate = MoveFactory.Clone(current);
                    candidate.id = Guid.NewGuid().ToString("N");
                    candidate.name = name == null ? null : name.Trim();
                    if (!SaveValidated(candidate, true, out error)) return false;
                    copy = candidate;
                    return true;
                }
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                error = "The copy could not be created; the original was preserved. " + exception.Message;
                return false;
            }
        }

        public bool Create(MoveDefinition move, out string error)
        {
            error = MoveValidator.Validate(move);
            if (error != null) return false;
            try { using (AcquireWriteLock()) return SaveValidated(move, true, out error); }
            catch (Exception exception) when (IsStorageError(exception))
            { error = "The new move was not saved. " + exception.Message; return false; }
        }

        public bool Update(MoveDefinition original, MoveDefinition edited, out string error)
        {
            error = ValidateSnapshot(original) ?? MoveValidator.Validate(edited);
            if (error != null) return false;
            if (original.id != edited.id) { error = "Editing cannot change a move ID. Use Copy to create another move."; return false; }
            try
            {
                using (AcquireWriteLock())
                {
                    if (!MatchSnapshot(original, out _, out error)) return false;
                    return SaveValidated(edited, false, out error);
                }
            }
            catch (Exception exception) when (IsStorageError(exception))
            { error = "The changes were not saved. " + exception.Message; return false; }
        }

        public bool Delete(MoveDefinition snapshot, out string error, string[] expectedSkills = null, string[] expectedGuards = null)
        {
            error = ValidateSnapshot(snapshot);
            if (error != null) return false;
            try
            {
                using (AcquireWriteLock())
                {
                    if (!MatchSnapshot(snapshot, out _, out error)) return false;
                    if ((expectedSkills != null || expectedGuards != null)
                        && !MatchBindings(expectedSkills, expectedGuards, out _, out _, out error)) return false;
                    // The marker is the commit point. A leftover backup can never resurrect this ID.
                    // Bindings resolve this deleted ID to their own defaults as part of loading.
                    string marker = JsonUtility.ToJson(new DeletedMove { id = snapshot.id, name = snapshot.name });
                    if (!WriteAtomic(directory, DeletedPath(snapshot.id), marker, out error)) return false;
                    error = null;
                    foreach (string suffix in new[] { "", ".bak", ".tmp" })
                    {
                        string path = MovePath(snapshot.id) + suffix;
                        try { if (File.Exists(path)) File.Delete(path); }
                        catch (Exception exception) when (IsStorageError(exception))
                        { Append(ref error, "Move removed; old file cleanup is pending. " + exception.Message); }
                    }
                    return true;
                }
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                error = "The move was not deleted. " + exception.Message;
                return false;
            }
        }

        [Serializable]
        private sealed class DeletedMove { public string id; public string name; }

        private static string ValidateSnapshot(MoveDefinition snapshot) =>
            MoveValidator.Validate(snapshot, allowLegacyFrames: true);

        private bool MatchSnapshot(MoveDefinition snapshot, out MoveDefinition current, out string error)
        {
            if (!TryLoad(snapshot.id, out current, out error)) return false;
            if (JsonUtility.ToJson(current) == JsonUtility.ToJson(snapshot)) return true;
            current = null;
            error = "This move changed after the dialog opened. Select it again and review the action.";
            return false;
        }

        private FileStream AcquireWriteLock()
        {
            Directory.CreateDirectory(directory);
            return new FileStream(Path.Combine(directory, ".move-store.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None);
        }

        private string MovePath(string id) => Path.Combine(directory, id + ".json");
        private string DeletedPath(string id) => Path.Combine(directory, id + ".deleted");
        private bool IsDeleted(string id) => MoveValidator.IsValidId(id) && File.Exists(DeletedPath(id));

        private static bool ReadMove(string path, string id, out MoveDefinition move, out string error)
        {
            move = null;
            if (!ReadText(path, out var json, out error)) return false;
            try
            {
                move = JsonUtility.FromJson<MoveDefinition>(json);
                error = MoveValidator.Validate(move, allowLegacyKnees: true, allowLegacyFrames: true, allowLegacyDuration: true);
                if (error == null && move.id != id) error = "The file does not match the move ID.";
                if (error == null)
                {
                    if (move.duration > MoveValidator.MaxDuration) CompressLegacyTiming(move);
                    bool adjusted = false;
                    foreach (var track in move.tracks)
                    {
                        if (track.joint != JointId.LeftKnee && track.joint != JointId.RightKnee) continue;
                        foreach (var key in track.keys)
                        {
                            if (key.angle <= 0f) continue;
                            key.angle = 0f;
                            adjusted = true;
                        }
                    }
                    if (adjusted) error = "Legacy knee poses were limited to the safe bend direction in memory. The saved file was preserved.";
                    if (MoveValidator.Validate(move) != null) Append(ref error, "This legacy move exceeds 20 frames; reduce its frames before saving or equipping. The original was preserved.");
                    return true;
                }
                move = null;
            }
            catch (ArgumentException exception)
            {
                error = "Invalid move JSON: " + exception.Message;
            }
            return false;
        }

        private static void CompressLegacyTiming(MoveDefinition move)
        {
            var times = new SortedSet<float> { 0f, move.duration };
            foreach (var track in move.tracks)
                foreach (var key in track.keys) times.Add(key.time);

            // Retain shared frames even if two distinct legacy times round to the same float.
            var scaled = new Dictionary<float, float>(times.Count);
            float next = MoveValidator.MaxDuration;
            int index = times.Count - 1;
            foreach (float time in times.Reverse())
            {
                float target = (float)(time * (double)MoveValidator.MaxDuration / move.duration);
                float mapped = Math.Min(next, Math.Max(BitConverter.Int32BitsToSingle(index--), target));
                scaled.Add(time, mapped);
                if (mapped > 0f)
                    next = BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(mapped) - 1);
            }
            foreach (var track in move.tracks)
                foreach (var key in track.keys) key.time = scaled[key.time];
            move.duration = MoveValidator.MaxDuration;
        }

        private static void Append(ref string message, string addition)
        {
            message = message == null ? addition : message + "\n" + addition;
        }
    }
}
