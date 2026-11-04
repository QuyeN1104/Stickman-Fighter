using System;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace StickFighter.Tests
{
    public sealed class MoveLibraryUiTests
    {
        [Test]
        public void DetailActions_UseTheSelectedMoveForEditAssignCopyAndDelete()
        {
            var parent = new GameObject("Library fixture", typeof(RectTransform));
            parent.SetActive(false);
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UIReview/Prefabs/Library.prefab");
                var screen = UnityEngine.Object.Instantiate(prefab, parent.transform, false);
                var type = Type.GetType("StickFighter.MoveLibraryController, Assembly-CSharp", true);
                var view = screen.AddComponent(type);
                type.GetMethod("Initialize").Invoke(view, new object[] { screen.transform });
                var one = MoveFactory.Punch(); var two = MoveFactory.Guard();
                var moves = new List<MoveDefinition> { one, two };
                var skills = new string[SkillLoadout.Count]; var guards = new string[SkillLoadout.GuardCount];
                for (int i = 0; i < skills.Length; i++) skills[i] = SkillLoadout.DefaultId(i);
                for (int i = 0; i < guards.Length; i++) guards[i] = SkillLoadout.DefaultGuardId(i);
                guards[0] = two.id;
                type.GetMethod("Refresh").Invoke(view, new object[] { moves, skills, guards, two.id });
                var detail = screen.transform.Find("Straight punchDetails");
                Assert.That(detail.Find("Button EQUIP B"), Is.Null);
                Assert.That(detail.Find("Button EQUIP").GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("ASSIGN"));
                Assert.That(detail.Find("Assigned controls").GetComponent<TextMeshProUGUI>().text, Does.Contain("D / CENTER"));
                Assert.That(detail.Find("Guard stamina profile").GetComponent<TextMeshProUGUI>().text, Does.Contain("ST/s"));
                var names = new[] { "EDIT", "EQUIP", "COPY", "DELETE" };
                var events = new[] { "EditRequested", "AssignRequested", "CopyRequested", "DeleteRequested" };
                for (int i = 0; i < names.Length; i++)
                {
                    MoveDefinition selected = null;
                    type.GetEvent(events[i]).AddEventHandler(view, (Action<MoveDefinition>)(value => selected = value));
                    detail.Find("Button " + names[i]).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                    Assert.That(selected?.id, Is.EqualTo(two.id), names[i]);
                    Assert.That(selected, Is.Not.SameAs(two));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(parent); }
        }
    }
}
