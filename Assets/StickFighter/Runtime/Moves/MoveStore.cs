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
                    if (MoveValidator.IsValidId(id)) ids.Add(id);
                }
                foreach (var id in ids)
                {
                    if (moves.Count == MoveValidator.MaxMoves)
                    {
                        Append(ref warning, "The library limit is 128 moves; additional files were left untouched.");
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
            var path = MovePath(move.id);
            try
            {
                if (File.Exists(path) && !ReadMove(path, move.id, out _, out error))
                {
                    error = "The existing file is invalid and was preserved. Save a copy with a new ID. " + error;
                    return false;
                }
                if (!File.Exists(path))
                {
                    var count = 0;
                    if (Directory.Exists(directory))
                        foreach (var existing in Directory.EnumerateFiles(directory, "*.json"))
                            if (MoveValidator.IsValidId(Path.GetFileNameWithoutExtension(existing))) count++;
                    if (count >= MoveValidator.MaxMoves)
                    {
                        error = "The library is full (128 moves).";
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

        public string[] LoadLoadout(out string warning)
        {
            warning = null;
            var path = Path.Combine(directory, "loadout.json");
            if (!File.Exists(path) && !File.Exists(path + ".bak")) return new string[2];
            if (!ReadLoadout(path, out var loadout, out warning))
            {
                if (!ReadLoadout(path + ".bak", out loadout, out _)) return new string[2];
                warning = "Loaded the previous loadout backup. The original file was preserved. " + warning;
            }
            var ids = new[] { loadout.a, loadout.b };
            for (var slot = 0; slot < ids.Length; slot++)
            {
                if (string.IsNullOrEmpty(ids[slot])) continue;
                if (!TryLoad(ids[slot], out _, out var error))
                {
                    Append(ref warning, "Slot " + (slot == 0 ? "A" : "B") + " is unavailable: " + error);
                    ids[slot] = null;
                }
                else if (error != null) Append(ref warning, error);
            }
            return ids;
        }

        public bool SaveLoadout(string a, string b, out string error)
        {
            error = null;
            foreach (var id in new[] { a, b })
                if (!string.IsNullOrEmpty(id) && !TryLoad(id, out _, out error)) return false;
            var path = Path.Combine(directory, "loadout.json");
            if (File.Exists(path) && !ReadLoadout(path, out _, out error))
            {
                error = "The existing invalid loadout was preserved. " + error;
                return false;
            }
            return WriteAtomic(path, JsonUtility.ToJson(new Loadout { a = a, b = b }, true), out error);
        }

        private string MovePath(string id) => Path.Combine(directory, id + ".json");

        private static bool ReadMove(string path, string id, out MoveDefinition move, out string error)
        {
            move = null;
            if (!ReadText(path, out var json, out error)) return false;
            try
            {
                move = JsonUtility.FromJson<MoveDefinition>(json);
                error = MoveValidator.Validate(move);
                if (error == null && move.id != id) error = "The file does not match the move ID.";
                if (error == null) return true;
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
                if (loadout == null || loadout.schemaVersion != 1 ||
                    (!string.IsNullOrEmpty(loadout.a) && !MoveValidator.IsValidId(loadout.a)) ||
                    (!string.IsNullOrEmpty(loadout.b) && !MoveValidator.IsValidId(loadout.b)))
                {
                    error = "The loadout format or move IDs are invalid.";
                    loadout = null;
                    return false;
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
