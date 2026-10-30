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
