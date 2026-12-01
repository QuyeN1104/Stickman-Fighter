using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace StickFighter.Tests
{
    // Shared by EditMode tests and the external rules checker, which supplies only a JSON codec shim.
    public sealed class MoveManagementChecks
    {
        private readonly string directory;
        private int checks;

        private MoveManagementChecks(string directory) { this.directory = directory; }

        public static string Run(string directory)
        {
            var test = new MoveManagementChecks(directory);
            test.DefaultsAndGuardBalance();
            test.CopyAndRename();
            test.DeleteAndRecoverBindings();
            test.StaleConfirmationAndInvalidId();
            test.FailedDeleteCommit();
            test.CopyLimitsAndConcurrentWriters();
            test.AssignAndUnassign();
            return test.checks + " move management and guard balance checks passed.";
        }

        private void Require(bool value, string message)
        {
            checks++;
            if (!value) throw new InvalidOperationException(message);
        }
        private MoveStore Store(string name, out string path)
        {
            path = Path.Combine(directory, name);
            Directory.CreateDirectory(path);
            return new MoveStore(path);
        }
        private static string FileFor(string path, string id) => Path.Combine(path, id + ".json");
        private static string[] DefaultSkills()
        {
            var ids = new string[SkillLoadout.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = SkillLoadout.DefaultId(i);
            return ids;
        }
        private static string[] DefaultGuards()
        {
            var ids = new string[SkillLoadout.GuardCount];
            for (int i = 0; i < ids.Length; i++) ids[i] = SkillLoadout.DefaultGuardId(i);
            return ids;
        }

        private void DefaultsAndGuardBalance()
        {
            var ids = new HashSet<string>();
            foreach (MoveKind kind in Enum.GetValues(typeof(MoveKind)))
            {
                var move = MoveFactory.CreateDefault(kind);
                Require(move.kind == kind && MoveValidator.Validate(move) == null, "Wrong default template for " + kind);
                Require(MoveValidator.FrameCount(move) == 5 && ids.Add(move.id), "Template needs five editable frames and a fresh identity");
                Require(move.id != MoveFactory.CreateDefault(kind).id, "Repeated create reused the draft ID");
            }
            var settings = new GuardSettings(); var body = new FighterProportions();
            var basic = MoveFactory.Guard();
            float entry = GuardRules.Cost(basic, body, null, settings);
            Require(entry > 14.4f && entry < 14.8f, "Compact guard entry did not become about 14.6 ST");
            var high = MoveFactory.Guard(SkillGesture.Up);
            var low = MoveFactory.Guard(SkillGesture.Down);
            float highComplexity = GuardRules.Complexity(high, body), lowComplexity = GuardRules.Complexity(low, body);
            float highRate = GuardRules.HeldRecovery(highComplexity, settings), lowRate = GuardRules.HeldRecovery(lowComplexity, settings);
            Require(highComplexity > lowComplexity, "Default high guard should require a longer pose path");
            Require(Math.Abs(highRate - GuardRules.HeldRecoveryRate) < .001f
                && Math.Abs(lowRate - GuardRules.HeldRecoveryRate) < .001f,
                "Every held guard must recover from empty to full in seven seconds");
            for (int i = 0; i < SkillLoadout.GuardCount; i++)
                Require(Math.Abs(GuardRules.HeldRecovery(GuardRules.Complexity(MoveFactory.Guard((SkillGesture)i), body), settings)
                    - GuardRules.HeldRecoveryRate) < .001f, "A default guard changed the seven-second held recovery time");
            var renamed = MoveFactory.Clone(high); renamed.name = "Renamed high";
            Require(GuardRules.HeldRecovery(GuardRules.Complexity(renamed, body), settings) == highRate,
                "Changing a name affected the stamina profile");
            Require(Math.Abs(GuardRules.Recover(0, true, GuardRules.HeldRecoverySeconds, settings, highComplexity)
                - GuardRules.MaxStamina) < .001f, "Held recovery did not fill stamina in seven seconds");
            Require(GuardRules.Recover(0, false, GuardRules.ReleasedRecoverySeconds, settings, highComplexity)
                == GuardRules.MaxStamina, "Released recovery did not fill stamina in five seconds");
            Require(GuardRules.Recover(GuardRules.MaxStamina - 1f, true, 3, settings, lowComplexity)
                == GuardRules.MaxStamina, "Held recovery exceeded maximum stamina");
            Require(GuardRules.HeldRecovery(float.NaN, settings) == 0f, "Invalid guard complexity produced recovery");
        }

        private void CopyAndRename()
        {
            var store = Store("copy-rename", out var path);
            var original = MoveFactory.Punch();
            Require(store.Create(original, out var error), error);
            var skills = DefaultSkills(); var guards = DefaultGuards();
            skills[0] = original.id; skills[12] = original.id;
            Require(store.SaveGestureBindings(skills, guards, out error), error);
            string sourceBytes = File.ReadAllText(FileFor(path, original.id));
            string bindingsBytes = File.ReadAllText(Path.Combine(path, "loadout.json"));
            Require(store.Copy(original, "Punch copy", out var copy, out error), error);
            Require(copy.id != original.id && copy.name == "Punch copy" && copy.kind == original.kind, "Copy did not get an independent ID/name");
            var identityCheck = MoveFactory.Clone(copy);
            identityCheck.id = original.id; identityCheck.name = original.name;
            Require(JsonUtility.ToJson(identityCheck) == JsonUtility.ToJson(original), "Copy changed pose frames");
            Require(File.ReadAllText(FileFor(path, original.id)) == sourceBytes, "Copy changed original bytes");
            Require(File.ReadAllText(Path.Combine(path, "loadout.json")) == bindingsBytes, "Copy changed loadout bytes");
            var edited = MoveFactory.Clone(copy); edited.tracks[0].keys[0].angle = 5f;
            Require(store.Update(copy, edited, out error), error);
            Require(File.ReadAllText(FileFor(path, original.id)) == sourceBytes, "Editing copy changed original");
            Require(store.Delete(edited, out error), error);
            Require(File.Exists(FileFor(path, original.id)) && !File.Exists(FileFor(path, edited.id) + ".bak"), "Deleting copy removed original or retained its backup");
            var renamed = MoveFactory.Clone(original); renamed.name = "Renamed original";
            Require(store.Update(original, renamed, out error), error);
            Require(store.LoadAll(out _).Count == 1 && store.TryLoad(original.id, out var loaded, out _) && loaded.name == renamed.name,
                "Rename added a separate move or changed identity");
            var restoredSkills = store.LoadGestureBindings(out _, out _);
            Require(restoredSkills[0] == original.id && restoredSkills[12] == original.id, "Rename lost assignments");
            Require(!store.Create(renamed, out _), "Create overwrote an existing move ID");
            Require(!store.Copy(original, "stale", out _, out _), "Copy used a stale snapshot after rename");
        }

        private void DeleteAndRecoverBindings()
        {
            var store = Store("delete-backup", out var path);
            var guard = MoveFactory.Guard(); var other = MoveFactory.Kick();
            Require(store.Create(guard, out var error) && store.Create(other, out error), error);
            var newer = MoveFactory.Clone(guard); newer.name = "Guard to delete";
            Require(store.Update(guard, newer, out error), error);
            string backup = FileFor(path, guard.id) + ".bak";
            string backupBytes = File.ReadAllText(backup), otherBytes = File.ReadAllText(FileFor(path, other.id));
            var skills = DefaultSkills(); var guards = DefaultGuards();
            skills[2] = newer.id; skills[19] = newer.id; skills[7] = other.id;
            guards[0] = newer.id; guards[4] = newer.id;
            Require(store.SaveGestureBindings(skills, guards, out error), error);
            var wrongKind = MoveFactory.Clone(newer); wrongKind.kind = MoveKind.Punch;
            Require(!store.Update(newer, wrongKind, out error) && error.Contains("D guard"), "Changing the type invalidated D bindings");
            Require(store.Delete(newer, out error, skills, guards), error);
            Require(!File.Exists(FileFor(path, newer.id)) && !File.Exists(backup), "Delete did not clean up primary and backup");
            Require(File.ReadAllText(FileFor(path, other.id)) == otherBytes, "Delete changed another move");
            var loadedSkills = store.LoadGestureBindings(out var warning, out var loadedGuards);
            Require(warning == null && loadedSkills[2] == SkillLoadout.DefaultId(2) && loadedSkills[19] == SkillLoadout.DefaultId(19),
                "Deleted skill IDs did not fall back to their own defaults");
            Require(loadedSkills[7] == other.id && loadedGuards[0] == SkillLoadout.DefaultGuardId(0) && loadedGuards[4] == SkillLoadout.DefaultGuardId(4),
                "Deletion changed unrelated assignments or missed a guard slot");
            File.WriteAllText(backup, backupBytes);
            Require(!store.TryLoad(newer.id, out _, out _), "Deleted move resurrected from a leftover backup");
            Require(store.LoadAll(out _).Count == 1, "A deleted backup was counted as an available move");
            Require(!store.Save(newer, out _) && !store.Create(newer, out _), "Stale editor resurrected a deleted move");
            Require(!store.Delete(newer, out _), "A repeated confirmation was treated as a new deletion");
        }

        private void StaleConfirmationAndInvalidId()
        {
            var store = Store("stale", out var path);
            var original = MoveFactory.Punch();
            Require(store.Create(original, out var error), error);
            var skills = store.LoadGestureBindings(out _, out var guards);
            var changed = MoveFactory.Clone(original); changed.name = "Changed while open";
            Require(store.Update(original, changed, out error), error);
            string currentBytes = File.ReadAllText(FileFor(path, changed.id));
            Require(!store.Delete(original, out _, skills, guards), "Stale move confirmation was accepted");
            var next = (string[])skills.Clone(); next[3] = changed.id;
            Require(store.SaveGestureBindings(next, guards, out error), error);
            Require(!store.Delete(changed, out _, skills, guards), "Delete accepted a stale list of affected controls");
            var invalid = MoveFactory.Clone(changed); invalid.id = "../other";
            Require(!store.Delete(invalid, out _) && !store.Copy(invalid, "bad", out _, out _), "Invalid ID reached the filesystem");
            Require(File.ReadAllText(FileFor(path, changed.id)) == currentBytes && !File.Exists(Path.Combine(path, changed.id + ".deleted")),
                "Rejected confirmation changed data");
        }

        private void FailedDeleteCommit()
        {
            var store = Store("failed-commit", out var path);
            var move = MoveFactory.Guard(); Require(store.Create(move, out var error), error);
            var renamed = MoveFactory.Clone(move); renamed.name = "Protected before commit";
            Require(store.Update(move, renamed, out error), error);
            var skills = DefaultSkills(); var guards = DefaultGuards(); guards[1] = move.id;
            Require(store.SaveGestureBindings(skills, guards, out error), error);
            string file = FileFor(path, move.id), primary = File.ReadAllText(file), backup = File.ReadAllText(file + ".bak");
            Directory.CreateDirectory(Path.Combine(path, move.id + ".deleted"));
            Require(!store.Delete(renamed, out _, skills, guards), "Deletion reported success without its commit marker");
            Require(File.ReadAllText(file) == primary && File.ReadAllText(file + ".bak") == backup, "Failed commit removed move data");
            store.LoadGestureBindings(out _, out var restored); Require(restored[1] == move.id, "Failed commit unassigned the guard");
        }

        private void CopyLimitsAndConcurrentWriters()
        {
            var store = Store("copy-limits", out var path);
            var original = MoveFactory.Punch(); Require(store.Create(original, out var error), error);
            for (int i = 1; i < MoveValidator.MaxMoves - 1; i++) Require(store.Create(MoveFactory.Kick(), out error), error);
            var one = Task.Run(() => store.Copy(original, "Concurrent one", out _, out _));
            var two = Task.Run(() => store.Copy(original, "Concurrent two", out _, out _));
            Task.WaitAll(one, two);
            Require(one.Result != two.Result && store.LoadAll(out _).Count == MoveValidator.MaxMoves, "Concurrent copies exceeded capacity or neither succeeded");
            Require(!store.Copy(original, "Over limit", out _, out _) && store.LoadAll(out _).Count == MoveValidator.MaxMoves,
                "Copy exceeded 50 moves");
            using (new FileStream(Path.Combine(path, ".move-store.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Require(!store.Delete(original, out _) && !store.Copy(original, "Locked", out _, out _), "A busy writer changed the library");
            Require(store.TryLoad(original.id, out _, out _), "Capacity or lock failure removed the original");

            var legacyStore = Store("legacy-copy", out var legacyPath);
            var legacy = MoveFactory.Guard();
            foreach (var track in legacy.tracks)
            {
                track.keys.Clear();
                for (int i = 0; i <= 20; i++) track.keys.Add(new PoseKey { time = legacy.duration * i / 20f });
            }
            string raw = JsonUtility.ToJson(legacy), legacyFile = FileFor(legacyPath, legacy.id);
            File.WriteAllText(legacyFile, raw);
            Require(legacyStore.TryLoad(legacy.id, out var loaded, out _), "Legacy source should stay readable for editing");
            Require(!legacyStore.Copy(loaded, "Too many frames", out _, out _), "Copy bypassed the twenty-frame limit");
            Require(File.ReadAllText(legacyFile) == raw && legacyStore.LoadAll(out _).Count == 1, "Rejected legacy copy changed source data");
        }

        private void AssignAndUnassign()
        {
            var store = Store("assign", out _);
            var guard = MoveFactory.Guard(); var attack = MoveFactory.Kick();
            Require(store.Create(guard, out var error) && store.Create(attack, out error), error);
            var skills = DefaultSkills(); var guards = DefaultGuards();
            skills[0] = guard.id; skills[8] = attack.id; skills[17] = guard.id; guards[0] = guard.id;
            Require(store.SaveGestureBindings(skills, guards, out error), error);
            var selection = SkillLoadout.SelectionFor(guard.id, skills, guards);
            Require(selection[0] && selection[20] && !selection[17], "Assign dialog included a hidden legacy D attack slot");
            selection[0] = false; selection[20] = false; selection[14] = true; selection[24] = true;
            Require(store.Assign(guard, selection, skills, guards, out error), error);
            var next = store.LoadGestureBindings(out _, out var nextGuards);
            Require(next[0] == SkillLoadout.DefaultId(0) && next[14] == guard.id && next[8] == attack.id && next[17] == guard.id,
                "Assign did not limit changes to selected and previously used visible slots");
            Require(nextGuards[0] == SkillLoadout.DefaultGuardId(0) && nextGuards[4] == guard.id, "D assignments were not updated");
            Require(!store.Assign(guard, selection, skills, guards, out _), "A stale assignment could overwrite newer controls");
            var bad = new bool[SkillLoadout.TotalCount]; bad[21] = true;
            Require(!store.Assign(attack, bad, next, nextGuards, out _), "Attack was assigned to held guard");
            bad[21] = false; bad[15] = true;
            Require(!store.Assign(attack, bad, next, nextGuards, out _), "Assign changed a hidden legacy D slot");
        }
    }
}
