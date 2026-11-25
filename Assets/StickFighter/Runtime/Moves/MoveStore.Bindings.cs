using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static StickFighter.MoveFileStorage;

namespace StickFighter
{
    public sealed partial class MoveStore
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
            return WriteAtomic(directory, path, JsonUtility.ToJson(new Loadout
            {
                schemaVersion = 3, gestures = (string[])ids.Clone(), guards = (string[])guards.Clone(), guard = guards[0],
                a = SkillLoadout.IsBuiltin(ids[0]) ? null : ids[0], b = SkillLoadout.IsBuiltin(ids[5]) ? null : ids[5]
            }, true), out error);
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
    }
}
