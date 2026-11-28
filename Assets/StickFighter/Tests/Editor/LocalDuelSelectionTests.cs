using System;
using System.Reflection;
using NUnit.Framework;

namespace StickFighter.Tests
{
    public sealed class LocalDuelSelectionTests
    {
        private const BindingFlags SelectionMembers = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly Type SelectionType = Type.GetType("StickFighter.LocalDuelSelection, Assembly-CSharp", true);
        private object selection;

        [SetUp]
        public void SetUp() => CreateSelector(3);

        [Test]
        public void SkinSelection_WaitsForBothPlayersAndKeepsTheirChoices()
        {
            Call("Browse", 0, -1, 0);
            Assert.That(Call("Cursor", 0), Is.EqualTo(2));
            Call("Browse", 0, 0, 1);
            Assert.That(Call("Cursor", 0), Is.EqualTo(4));
            Call("Confirm", 0);
            Assert.That(Call("Browse", 0, 1, 0), Is.False);
            Call("Advance");
            Assert.That(Read("Stage"), Is.Zero);

            Assert.That(Call("Cursor", 1), Is.EqualTo(1));
            Call("Confirm", 1);
            Call("Advance");
            Assert.That(Read("Stage"), Is.EqualTo(1));
            Assert.That(Call("Skin", 0), Is.EqualTo(4));
            Assert.That(Call("Skin", 1), Is.EqualTo(1));
        }

        [Test]
        public void LoadoutSelection_ConfirmsThreeSlotsInOrderThenResetsBothPlayers()
        {
            Call("Confirm", 0);
            Call("Confirm", 1);
            Call("Advance");
            for (int slot = 0; slot < 3; slot++)
            {
                Assert.That(Read("Stage"), Is.EqualTo(slot + 1));
                Call("Browse", 0, slot == 2 ? -1 : slot, 0);
                Call("Confirm", 1);
                Call("Advance");
                Assert.That(Read("Stage"), Is.EqualTo(slot + 1));
                Call("Confirm", 0);
                Call("Advance");
                Assert.That(Call("Move", 0, slot), Is.EqualTo(slot));
                Assert.That(Call("Move", 1, slot), Is.EqualTo(1));
            }
            Assert.That(Read("Ready"), Is.True);
            Assert.That(Call("Confirm", 0), Is.False);

            Call("Reset");
            Assert.That(Read("Stage"), Is.Zero);
            Assert.That(Call("Skin", 0), Is.EqualTo(-1));
            Assert.That(Call("Move", 1, 2), Is.EqualTo(-1));
        }

        [Test]
        public void SavedMovePages_KeepCursorsIndependentAcrossTheLastPartialRow()
        {
            CreateSelector(13);
            Call("Confirm", 0);
            Call("Confirm", 1);
            Call("Advance");
            for (int row = 0; row < 4; row++) Call("Browse", 0, 0, 1);
            Assert.That(Call("Cursor", 0), Is.EqualTo(12));
            Assert.That(Call("Cursor", 1), Is.EqualTo(1));
            Assert.That(Call("Browse", 0, 1, 0), Is.False);
            Call("Confirm", 0);
            Call("Browse", 1, 1, 0);
            Call("Confirm", 1);
            Call("Advance");
            Assert.That(Call("Move", 0, 0), Is.EqualTo(12));
            Assert.That(Call("Move", 1, 0), Is.EqualTo(2));
        }

        private void CreateSelector(int count) =>
            selection = Activator.CreateInstance(SelectionType, SelectionMembers, null, new object[] { 5, count }, null);

        private object Call(string name, params object[] args) =>
            SelectionType.GetMethod(name, SelectionMembers).Invoke(selection, args);

        private object Read(string name) => SelectionType.GetProperty(name, SelectionMembers).GetValue(selection);
    }
}
