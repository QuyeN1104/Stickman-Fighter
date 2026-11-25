using System;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter.Tests
{
    public sealed class MoveLibraryUiTests
    {
        [Test]
        public void Library_SeparatesBackCaptionAndSelectedMoveActions()
        {
            var host = new GameObject("Library fixture", typeof(RectTransform));
            host.SetActive(false);
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UIReview/Prefabs/Library.prefab");
                var screen = UnityEngine.Object.Instantiate(prefab, host.transform, false);
                var back = screen.transform.Find("Button < Back").GetComponentInChildren<TextMeshProUGUI>(true);
                string caption = back.text;
                var template = screen.transform.Find("Button TAB_MOVES");
                var panelType = Type.GetType("StickFighter.SkillBindingsPanel, Assembly-CSharp", true);
                var modal = host.AddComponent(panelType);
                int savedSlot = -1;
                string savedId = null;
                Func<int, string, bool> assign = (index, id) => { savedSlot = index; savedId = id; return true; };
                panelType.GetMethod("Initialize").Invoke(modal, new object[] { host.transform,
                    template.GetComponentInChildren<TextMeshProUGUI>(true).font, template.GetComponent<Image>().sprite,
                    assign, new Action(() => { }), new GuardSettings(), 1f });

                var type = Type.GetType("StickFighter.MoveLibraryController, Assembly-CSharp", true);
                var view = screen.AddComponent(type);
                type.GetMethod("Initialize").Invoke(view, new object[] { screen.transform, null, modal, new Action<string>(_ => { }) });
                var punch = MoveFactory.Punch();
                var guard = MoveFactory.Guard();
                var skills = new string[SkillLoadout.Count];
                var guards = new string[SkillLoadout.GuardCount];
                skills[0] = punch.id;
                type.GetMethod("Refresh").Invoke(view, new object[] { new List<MoveDefinition> { punch, guard }, skills, guards, null });
                Assert.That(back.text, Is.EqualTo(caption));

                var workspace = screen.transform.Find("Customize workspace/Moves and loadout");
                var modalRoot = host.transform.Find("Customize modal overlay/Customize modal");
                var stats = modalRoot.Find("Move details");
                MoveDefinition edited = null;
                MoveDefinition deleted = null;
                type.GetEvent("EditRequested").AddEventHandler(view, new Action<MoveDefinition>(move => edited = move));
                type.GetEvent("DeleteRequested").AddEventHandler(view, new Action<MoveDefinition>(move => deleted = move));
                workspace.Find("Move library/Saved move 1").GetComponent<Button>().onClick.Invoke();
                Assert.That(modalRoot.Find("Message").GetComponent<TextMeshProUGUI>().text, Does.Not.Contain("frames"));
                Assert.That(stats.Find("Defense value").GetComponent<TextMeshProUGUI>().text, Is.EqualTo("70%"));
                Assert.That(((RectTransform)stats.Find("Attack bar/Fill")).anchorMax.x, Is.Zero);
                Assert.That(((RectTransform)stats.Find("Stun bar/Fill")).anchorMax.x, Is.Zero);
                var editButton = modalRoot.Find("Confirm").GetComponent<Button>();
                var deleteButton = stats.Find("Delete move").GetComponent<Button>();
                float stunBarY = ((RectTransform)stats.Find("Stun bar")).anchoredPosition.y;
                Assert.That(((RectTransform)editButton.transform).anchoredPosition.y, Is.LessThan(stunBarY));
                Assert.That(((RectTransform)deleteButton.transform).anchoredPosition.y, Is.LessThan(stunBarY));
                editButton.onClick.Invoke();
                Assert.That(edited?.id, Is.EqualTo(guard.id));
                Assert.That(edited, Is.Not.SameAs(guard));

                workspace.Find("Move library/Saved move 0").GetComponent<Button>().onClick.Invoke();
                var punchProfile = AttackProfile.For(MoveKind.Punch);
                float stun = CombatImpact.Evaluate(punchProfile.Damage, punchProfile.MaxImpulse, 1f).Duration;
                Assert.That(stats.Find("Attack value").GetComponent<TextMeshProUGUI>().text, Is.EqualTo($"{punchProfile.Damage} HP"));
                Assert.That(stats.Find("Stun value").GetComponent<TextMeshProUGUI>().text, Is.EqualTo($"{stun:0.00} s"));
                Assert.That(((RectTransform)stats.Find("Defense bar/Fill")).anchorMax.x, Is.Zero);
                deleteButton.onClick.Invoke();
                Assert.That(deleted?.id, Is.EqualTo(punch.id));

                var slot = workspace.Find("Skill slots/Skill slot 0");
                Assert.That(slot.GetComponent<Button>(), Is.Null);
                slot.Find("Slot action").GetComponent<Button>().onClick.Invoke();
                var removalHeight = ((RectTransform)modalRoot).rect.height;
                modalRoot.Find("Confirm").GetComponent<Button>().onClick.Invoke();
                Assert.That(savedSlot, Is.Zero);
                Assert.That(savedId, Is.EqualTo(SkillLoadout.Punch));

                workspace.Find("Skill slots/Skill slot 3/Slot action").GetComponent<Button>().onClick.Invoke();
                Assert.That(stats.gameObject.activeSelf, Is.False);
                Assert.That(((RectTransform)modalRoot).rect.height, Is.GreaterThan(removalHeight));
                Assert.That(modalRoot.Find("Option 0").GetComponentInChildren<TextMeshProUGUI>(true).text, Does.Contain(guard.name));
                Assert.That(modalRoot.Find("Option 1").gameObject.activeSelf, Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        [TestCase("F", true)]
        [TestCase("A", false)]
        [TestCase("U", false)]
        [TestCase("K", false)]
        [TestCase("Escape", false)]
        public void KeyBinding_RejectsReservedAndAlreadyAssignedKeys(string name, bool expected)
        {
            var panel = Type.GetType("StickFighter.SkillBindingsPanel, Assembly-CSharp", true);
            var method = panel.GetMethod("CanUseKey");
            var keyType = method.GetParameters()[0].ParameterType;
            var keys = Array.CreateInstance(keyType, 4);
            string[] defaults = { "J", "K", "L", "LeftShift" };
            for (int i = 0; i < defaults.Length; i++) keys.SetValue(Enum.Parse(keyType, defaults[i]), i);
            Assert.That(method.Invoke(null, new object[] { Enum.Parse(keyType, name), 0, keys }), Is.EqualTo(expected));
        }
    }
}
