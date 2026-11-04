using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using System.Text;
using UnityEngine;

namespace StickFighter
{
    public sealed class MoveStore
    {
        [Serializable]
        private sealed class Loadout
        {
            public int schemaVersion = 1;
            public string a;
            public string b;
            public string[] gestures;
            public string guard;
            public string[] guards;
        }

        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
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
                return WriteAtomic(path, JsonUtility.ToJson(move, true), out error);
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
                    if (!WriteAtomic(DeletedPath(snapshot.id), marker, out error)) return false;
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

        public bool Assign(MoveDefinition snapshot, bool[] selected, string[] expectedSkills, string[] expectedGuards, out string error)
        {
            error = ValidateSnapshot(snapshot);
            if (error != null) return false;
            try
            {
                using (AcquireWriteLock())
                {
                    if (!MatchSnapshot(snapshot, out var current, out error)
                        || !MatchBindings(expectedSkills, expectedGuards, out var skills, out var guards, out error)) return false;
                    if (!SkillLoadout.ApplyAssignment(current.id, current.kind, selected, skills, guards, out var next, out var nextGuards))
                    { error = "Choose A-C combinations and valid D guard slots only."; return false; }
                    return SaveGestureBindingsCore(next, nextGuards, out error);
                }
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                error = "The assignments were not saved. " + exception.Message;
                return false;
            }
        }

        private bool MatchBindings(string[] expectedSkills, string[] expectedGuards,
            out string[] skills, out string[] guards, out string error)
        {
            skills = LoadGestureBindings(out error, out guards);
            if (error != null)
            { error = "Review the loadout before changing this move. " + error; return false; }
            if (SameIds(skills, expectedSkills) && SameIds(guards, expectedGuards)) return true;
            error = "The controls changed after the dialog opened. Close it and review the assignments again.";
            return false;
        }

        private static bool SameIds(string[] a, string[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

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

        public string[] LoadLoadout(out string warning)
        {
            string guard;
            var bindings = LoadBindings(out warning, out guard);
            return new[] { SkillLoadout.IsBuiltin(bindings[0]) ? null : bindings[0],
                SkillLoadout.IsBuiltin(bindings[5]) ? null : bindings[5] };
        }

        public bool SaveLoadout(string a, string b, out string error)
        {
            var bindings = LoadBindings(out _, out var guard);
            bindings[0] = a ?? SkillLoadout.Punch;
            bindings[5] = b ?? SkillLoadout.Kick;
            return SaveBindings(bindings, guard, out error);
        }

        public string[] LoadBindings(out string warning, out string guard)
        {
            var ids = LoadGestureBindings(out warning, out var guards);
            guard = guards[0]; return ids;
        }

        public string[] LoadGestureBindings(out string warning, out string[] guards)
        {
            warning = null;
            guards = new string[SkillLoadout.GuardCount];
            for (int i = 0; i < guards.Length; i++) guards[i] = SkillLoadout.DefaultGuardId(i);
            var ids = new string[SkillLoadout.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = SkillLoadout.DefaultId(i);
            var path = Path.Combine(directory, "loadout.json");
            if (!File.Exists(path) && !File.Exists(path + ".bak")) return ids;
            if (!ReadLoadout(path, out var loadout, out warning))
            {
                if (!ReadLoadout(path + ".bak", out loadout, out _)) return ids;
                warning = "Loaded the previous loadout backup. The original file was preserved. " + warning;
            }
            if (loadout.schemaVersion >= 2) Array.Copy(loadout.gestures, ids, ids.Length);
            else { ids[0] = loadout.a ?? ids[0]; ids[5] = loadout.b ?? ids[5]; }
            if (loadout.schemaVersion == 3) Array.Copy(loadout.guards, guards, guards.Length);
            else if (!string.IsNullOrEmpty(loadout.guard)) guards[0] = loadout.guard;
            var reported = new HashSet<string>();
            for (int i = 0; i < ids.Length; i++)
            {
                if (IsDeleted(ids[i])) { ids[i] = SkillLoadout.DefaultId(i); continue; }
                if (TryResolveBinding(ids[i], out _, out var error))
                {
                    if (error != null && reported.Add(ids[i])) Append(ref warning, error);
                    continue;
                }
                Append(ref warning, "Gesture slot " + i + " is unavailable: " + error);
                ids[i] = SkillLoadout.DefaultId(i);
            }
            for (int i = 0; i < guards.Length; i++)
            {
                if (IsDeleted(guards[i])) { guards[i] = SkillLoadout.DefaultGuardId(i); continue; }
                if (TryResolveBinding(guards[i], out var move, out var error) && move.kind == MoveKind.Guard) continue;
                Append(ref warning, "Guard " + SkillLoadout.GuardLabel((SkillGesture)i) + " is unavailable. " + error);
                guards[i] = SkillLoadout.DefaultGuardId(i);
            }
            return ids;
        }

        public bool TryResolveBinding(string id, out MoveDefinition move, out string error)
        {
            if (SkillLoadout.IsBuiltin(id)) { move = SkillLoadout.Builtin(id); error = null; return true; }
            if (!TryLoad(id, out move, out error)) return false;
            var invalid = MoveValidator.Validate(move);
            if (invalid == null) return true;
            error = invalid; move = null; return false;
        }

        public bool SaveBindings(string[] ids, string guard, out string error)
        {
            LoadGestureBindings(out _, out var guards);
            guards[0] = guard;
            return SaveGestureBindings(ids, guards, out error);
        }

        public bool SaveGestureBindings(string[] ids, string[] guards, out string error)
        {
            try
            {
                using (AcquireWriteLock()) return SaveGestureBindingsCore(ids, guards, out error);
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                error = "The controls could not be saved: " + exception.Message;
                return false;
            }
        }

        private bool SaveGestureBindingsCore(string[] ids, string[] guards, out string error)
        {
            error = null;
            if (ids == null || ids.Length != SkillLoadout.Count || guards == null || guards.Length != SkillLoadout.GuardCount)
            { error = "The control layout is invalid. Reopen the assignment screen."; return false; }
            foreach (string id in ids) if (!TryResolveBinding(id, out _, out error)) return false;
            foreach (string id in guards)
                if (!TryResolveBinding(id, out var guardMove, out error) || guardMove.kind != MoveKind.Guard)
                { error = error ?? "Choose only Guard moves for the guard directions."; return false; }
            var path = Path.Combine(directory, "loadout.json");
            if (File.Exists(path) && !ReadLoadout(path, out _, out error))
            { error = "The existing invalid loadout was preserved. " + error; return false; }
            return WriteAtomic(path, JsonUtility.ToJson(new Loadout
            {
                schemaVersion = 3, gestures = (string[])ids.Clone(), guards = (string[])guards.Clone(), guard = guards[0],
                a = SkillLoadout.IsBuiltin(ids[0]) ? null : ids[0], b = SkillLoadout.IsBuiltin(ids[5]) ? null : ids[5]
            }, true), out error);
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
                error = MoveValidator.Validate(move, allowLegacyKnees: true, allowLegacyFrames: true);
                if (error == null && move.id != id) error = "The file does not match the move ID.";
                if (error == null)
                {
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

        private static bool ReadLoadout(string path, out Loadout loadout, out string error)
        {
            loadout = null;
            if (!ReadText(path, out var json, out error)) return false;
            try
            {
                loadout = JsonUtility.FromJson<Loadout>(json);
                if (loadout == null || (loadout.schemaVersion != 1 && loadout.schemaVersion != 2 && loadout.schemaVersion != 3) ||
                    (!string.IsNullOrEmpty(loadout.a) && !MoveValidator.IsValidId(loadout.a)) ||
                    (!string.IsNullOrEmpty(loadout.b) && !MoveValidator.IsValidId(loadout.b)))
                {
                    error = "The loadout format or move IDs are invalid.";
                    loadout = null;
                    return false;
                }
                if (loadout.schemaVersion >= 2)
                {
                    if (loadout.gestures == null || loadout.gestures.Length != SkillLoadout.Count
                        || !SkillLoadout.ValidId(loadout.guard))
                    { error = "The gesture loadout is invalid."; loadout = null; return false; }
                    foreach (string id in loadout.gestures)
                        if (!SkillLoadout.ValidId(id)) { error = "A gesture binding is invalid."; loadout = null; return false; }
                }
                if (loadout.schemaVersion == 3)
                {
                    if (loadout.guards == null || loadout.guards.Length != SkillLoadout.GuardCount)
                    { error = "The five guard bindings are invalid."; loadout = null; return false; }
                    foreach (string id in loadout.guards)
                        if (!SkillLoadout.ValidId(id)) { error = "A guard binding is invalid."; loadout = null; return false; }
                }
                return true;
            }
            catch (ArgumentException exception)
            {
                error = "Invalid loadout JSON: " + exception.Message;
                return false;
            }
        }

        private static bool ReadText(string path, out string json, out string error)
        {
            json = null;
            error = null;
            try
            {
                if (!File.Exists(path))
                {
                    error = "The file is missing.";
                    return false;
                }
                var size = new FileInfo(path).Length;
                if (size <= 0 || size > MoveValidator.MaxJsonBytes)
                {
                    error = "The file is empty or exceeds 128 KiB.";
                    return false;
                }
                json = File.ReadAllText(path, Utf8);
                return true;
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                error = "The file could not be read: " + exception.Message;
                return false;
            }
        }

        private bool WriteAtomic(string path, string json, out string error)
        {
            error = null;
            var temporary = path + ".tmp";
            try
            {
                var bytes = Utf8.GetBytes(json);
                if (bytes.Length > MoveValidator.MaxJsonBytes)
                {
                    error = "The save exceeds 128 KiB.";
                    return false;
                }
                Directory.CreateDirectory(directory);
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                // Fail safely on filesystems without atomic replacement; never delete a valid save as a fallback.
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
                else File.Move(temporary, path);
                return true;
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                error = "The save failed; the previous file was preserved. " + exception.Message;
                return false;
            }
            finally
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch (Exception exception) when (IsStorageError(exception)) { }
            }
        }

        private static bool IsStorageError(Exception exception)
        {
            return exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException ||
                exception is NotSupportedException || exception is SecurityException;
        }

        private static void Append(ref string message, string addition)
        {
            message = message == null ? addition : message + "\n" + addition;
        }
    }
}
