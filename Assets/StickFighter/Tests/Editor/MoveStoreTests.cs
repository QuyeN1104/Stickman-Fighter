using System;
using System.IO;
using NUnit.Framework;

namespace StickFighter.Tests
{
    public sealed class MoveStoreTests
    {
        private string directory;
        private MoveStore store;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "StickFighterTests-" + Guid.NewGuid().ToString("N"));
            store = new MoveStore(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void FiveGuardBindings_RoundTripAndLegacyApiPreservesDirections()
        {
            var skills = new string[20]; var guards = new string[5];
            for (int i = 0; i < skills.Length; i++) skills[i] = SkillLoadout.DefaultId(i);
            for (int i = 0; i < guards.Length; i++) guards[i] = SkillLoadout.DefaultGuardId(i);
            var custom = MoveFactory.Guard(); Assert.That(store.Save(custom, out _), Is.True);
            guards[4] = custom.id;
            Assert.That(store.SaveGestureBindings(skills, guards, out var error), Is.True, error);
            store.LoadGestureBindings(out _, out var restored);
            CollectionAssert.AreEqual(guards, restored);
            Assert.That(store.SaveLoadout(null, null, out error), Is.True, error);
            store.LoadGestureBindings(out _, out restored);
            Assert.That(restored[4], Is.EqualTo(custom.id));
            string before = File.ReadAllText(Path.Combine(directory, "loadout.json"));
            guards[2] = SkillLoadout.Punch;
            Assert.That(store.SaveGestureBindings(skills, guards, out _), Is.False);
            Assert.That(File.ReadAllText(Path.Combine(directory, "loadout.json")), Is.EqualTo(before));
        }

        [Test]
        public void LegacyReverseKnee_IsAdjustedInMemoryWithoutRewritingSavedFile()
        {
            var move = MoveFactory.Kick();
            move.tracks.Find(track => track.joint == JointId.LeftKnee).keys[1].angle = 80f;
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, move.id + ".json");
            string original = UnityEngine.JsonUtility.ToJson(move);
            File.WriteAllText(path, original);
            Assert.That(store.TryLoad(move.id, out var loaded, out var warning), Is.True);
            Assert.That(loaded.tracks.Find(track => track.joint == JointId.LeftKnee).keys[1].angle, Is.Zero);
            Assert.That(warning, Does.Contain("Legacy knee"));
            Assert.That(MoveValidator.Validate(loaded), Is.Null);
            Assert.That(File.ReadAllText(path), Is.EqualTo(original));
        }

        [Test]
        public void LegacyLongMove_CompressesKeysAndKeepsItsAssignmentAndOriginalFile()
        {
            var move = MoveFactory.Kick();
            Assert.That(store.Save(move, out var error), Is.True, error);
            Assert.That(store.SaveLoadout(null, move.id, out error), Is.True, error);
            var path = Path.Combine(directory, move.id + ".json");
            move.duration = 1f;
            foreach (var track in move.tracks)
                foreach (var key in track.keys) key.time *= 2f;
            string original = UnityEngine.JsonUtility.ToJson(move);
            File.WriteAllText(path, original);

            Assert.That(store.LoadLoadout(out var warning)[1], Is.EqualTo(move.id));
            Assert.That(warning, Is.Null);
            Assert.That(store.TryResolveBinding(move.id, out var loaded, out error), Is.True, error);
            Assert.That(loaded.duration, Is.EqualTo(MoveValidator.MaxDuration));
            Assert.That(MoveValidator.FrameCount(loaded), Is.EqualTo(5));
            Assert.That(loaded.tracks[0].keys[1].time, Is.EqualTo(.125f));
            Assert.That(loaded.tracks[0].keys[1].angle, Is.EqualTo(move.tracks[0].keys[1].angle));
            Assert.That(store.Save(move, out _), Is.False);
            Assert.That(File.ReadAllText(path), Is.EqualTo(original));
        }

        [Test]
        public void FullLibrary_RejectsFiftyFirstMoveButAllowsUpdatingExistingMove()
        {
            MoveDefinition first = null;
            for (int i = 0; i < 50; i++)
            {
                var move = MoveFactory.Punch();
                if (first == null) first = move;
                Assert.That(store.Save(move, out var error), Is.True, error);
            }
            Assert.That(store.Save(MoveFactory.Kick(), out var reason), Is.False);
            Assert.That(reason, Does.Contain("50"));
            first.name = "Updated";
            Assert.That(store.Save(first, out reason), Is.True, reason);
        }

        [Test]
        public void GestureBindings_RoundTripAllTwentyAndDedicatedGuard()
        {
            var guard = MoveFactory.Guard();
            Assert.That(store.Save(guard, out _), Is.True);
            var ids = new string[SkillLoadout.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = SkillLoadout.DefaultId(i);
            ids[19] = guard.id;
            Assert.That(store.SaveBindings(ids, guard.id, out var error), Is.True, error);
            var restored = store.LoadBindings(out _, out var guardId);
            Assert.That(restored, Is.EqualTo(ids));
            Assert.That(guardId, Is.EqualTo(guard.id));
            Assert.That(store.SaveLoadout(null, null, out error), Is.True, error);
            Assert.That(store.LoadBindings(out _, out guardId)[19], Is.EqualTo(guard.id));
        }

        [Test]
        public void LegacyOversizedMove_RemainsReadableAndPreservedButCannotBeEquippedOrSaved()
        {
            var move = MoveLimitsTests.Frames(21);
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, move.id + ".json");
            string original = UnityEngine.JsonUtility.ToJson(move);
            File.WriteAllText(path, original);
            Assert.That(store.TryLoad(move.id, out _, out var warning), Is.True);
            Assert.That(warning, Does.Contain("20 frames"));
            Assert.That(store.TryResolveBinding(move.id, out _, out _), Is.False);
            Assert.That(store.Save(move, out _), Is.False);
            Assert.That(File.ReadAllText(path), Is.EqualTo(original));
        }

        [Test]
        public void SaveReload_PreservesBothCustomMovesAndLoadout()
        {
            var punch = MoveFactory.Punch();
            var kick = MoveFactory.Kick();
            punch.name = "My punch";
            punch.tracks[0].keys[1].angle = 17f;
            Assert.That(store.Save(punch, out var error), Is.True, error);
            Assert.That(store.Save(kick, out error), Is.True, error);
            Assert.That(store.SaveLoadout(punch.id, kick.id, out error), Is.True, error);
            var restarted = new MoveStore(directory);
            var ids = restarted.LoadLoadout(out var warning);
            Assert.That(warning, Is.Null);
            Assert.That(ids, Is.EqualTo(new[] { punch.id, kick.id }));
            Assert.That(restarted.TryLoad(ids[0], out var loaded, out error), Is.True, error);
            Assert.That(loaded.name, Is.EqualTo(punch.name));
            Assert.That(loaded.tracks[0].keys[1].angle, Is.EqualTo(17f));
        }

        [Test]
        public void CorruptPrimary_RecoversBackupAndRefusesDestructiveOverwrite()
        {
            var move = MoveFactory.Punch();
            Assert.That(store.Save(move, out var error), Is.True, error);
            move.name = "Newer name";
            Assert.That(store.Save(move, out error), Is.True, error);
            var path = Path.Combine(directory, move.id + ".json");
            File.WriteAllText(path, "{broken");
            Assert.That(store.TryLoad(move.id, out var loaded, out var warning), Is.True);
            Assert.That(loaded.name, Is.EqualTo("Power Punch"));
            Assert.That(warning, Does.Contain("backup"));
            Assert.That(store.Save(move, out error), Is.False);
            Assert.That(File.ReadAllText(path), Is.EqualTo("{broken"));
            Assert.That(File.Exists(path + ".bak"), Is.True);
        }

        [Test]
        public void FailedWrite_PreservesPreviousValidMove()
        {
            var move = MoveFactory.Punch();
            Assert.That(store.Save(move, out var error), Is.True, error);
            var path = Path.Combine(directory, move.id + ".json");
            var previous = File.ReadAllText(path);
            Directory.CreateDirectory(path + ".tmp");
            move.name = "Unsaved edit";
            Assert.That(store.Save(move, out error), Is.False);
            Assert.That(File.ReadAllText(path), Is.EqualTo(previous));
        }

        [Test]
        public void MissingMove_DisablesOnlyItsBinding()
        {
            var punch = MoveFactory.Punch();
            var kick = MoveFactory.Kick();
            Assert.That(store.Save(punch, out _), Is.True);
            Assert.That(store.Save(kick, out _), Is.True);
            Assert.That(store.SaveLoadout(punch.id, kick.id, out _), Is.True);
            File.Delete(Path.Combine(directory, punch.id + ".json"));
            var ids = store.LoadLoadout(out var warning);
            Assert.That(ids[0], Is.Null);
            Assert.That(ids[1], Is.EqualTo(kick.id));
            Assert.That(warning, Does.Contain("Slot A"));
        }

        [Test]
        public void OversizedOrInvalidFile_IsPreservedAndExcludedFromLibrary()
        {
            Directory.CreateDirectory(directory);
            var id = Guid.NewGuid().ToString("N");
            var path = Path.Combine(directory, id + ".json");
            File.WriteAllText(path, new string(' ', MoveValidator.MaxJsonBytes + 1));
            Assert.That(store.LoadAll(out var warning), Is.Empty);
            Assert.That(warning, Does.Contain("128 KiB"));
            Assert.That(File.Exists(path), Is.True);
            Assert.That(store.TryLoad("../loadout", out _, out _), Is.False);
        }
    }
}
