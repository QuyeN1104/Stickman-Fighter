using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace StickFighter.Tests
{
    public sealed class CombatHudRegressionTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject host, screen;
        private Component game, controls, player, opponent;

        [SetUp]
        public void SetUp()
        {
            dashClicks = 0;
            host = new GameObject("Combat HUD regression", typeof(RectTransform));
            host.SetActive(false);
            host.GetComponent<RectTransform>().sizeDelta = new Vector2(1600, 900);
            game = Add("OfflineGameController", host);
            var clock = Add("CombatTimeEffects", host);
            Set(game, "timeEffects", clock);
            player = Fighter("Player"); opponent = Fighter("Opponent");
            Set(game, "player", player); Set(game, "opponent", opponent);
        }

        [TearDown]
        public void TearDown() { UnityEngine.Object.DestroyImmediate(host); }

        [TestCase("Training")]
        [TestCase("Battle")]
        public void RefreshHealth_WithoutLegacyBarReferences_UpdatesBothFighters(string screenName)
        {
            BuildControls(screenName);
            foreach (Transform child in screen.transform)
            {
                if (child.name.EndsWith("HealthTrack", StringComparison.Ordinal)
                    || child.name.EndsWith("HealthFill", StringComparison.Ordinal)
                    || child.name == "Player Name Surface" || child.name == "Opponent Name Surface"
                    || child.name == "TimerPlate" || child.name == "Training Title Surface")
                    Assert.That(child.gameObject.activeSelf, Is.False, child.name);
            }
            Refresh();
            Assert.That(Width("Player HUD/HP fill"), Is.EqualTo(440));
            Set(player, "<Health>k__BackingField", 365);
            Set(player, "<Stamina>k__BackingField", 82f);
            Set(opponent, "<Health>k__BackingField", 140);
            Set(opponent, "<Stamina>k__BackingField", 18f);
            Assert.DoesNotThrow(Refresh);
            Assert.That(Width("Player HUD/HP fill"), Is.EqualTo(321.2f).Within(.01f));
            Assert.That(Width("Player HUD/ST fill"), Is.EqualTo(180.4f).Within(.01f));
            Assert.That(Width("Opponent HUD/HP fill"), Is.EqualTo(123.2f).Within(.01f));
            Assert.That(Width("Opponent HUD/ST fill"), Is.EqualTo(39.6f).Within(.01f));
            Assert.That(screen.transform.Find("Player HUD/HP number").GetComponent<TextMeshProUGUI>().text, Is.EqualTo("HP 365 / 500"));
            Set(opponent, "<Health>k__BackingField", 0);
            Refresh();
            Assert.That(Width("Opponent HUD/HP fill"), Is.Zero);
        }

        [TestCase(1600, 900)]
        [TestCase(2340, 900)]
        [TestCase(1600, 1200)]
        public void Controls_HaveThreeTapSkillsAndHeldGuardWithoutDirections(float width, float height)
        {
            BuildControls("Battle");
            var parent = (RectTransform)screen.transform;
            parent.sizeDelta = new Vector2(width, height);
            var left = (RectTransform)screen.transform.Find("Button LEFT");
            var jump = (RectTransform)screen.transform.Find("Button JUMP");
            var guard = (RectTransform)screen.transform.Find("Button GUARD");
            var skill = (RectTransform)screen.transform.Find("Button C");
            Assert.That(left.pivot, Is.EqualTo(Vector2.zero));
            Assert.That(left.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(left.anchoredPosition.y, Is.GreaterThan(jump.anchoredPosition.y));
            Assert.That(left.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("LEFT"));
            AssertInside(left, parent);
            AssertInside(jump, parent);
            var guardCorners = new Vector3[4]; var skillCorners = new Vector3[4];
            guard.GetWorldCorners(guardCorners); skill.GetWorldCorners(skillCorners);
            Assert.That(guard.anchorMin, Is.EqualTo(new Vector2(1, 0)));
            Assert.That(guardCorners[0].y, Is.EqualTo(skillCorners[0].y).Within(.01f));
            Assert.That(guardCorners[0].x, Is.GreaterThan(skillCorners[3].x));
            Assert.That(guardCorners[3].x, Is.LessThan(parent.rect.xMax + parent.position.x));
            Assert.That(screen.transform.Find("Button CONFIGURE SKILLS"), Is.Null);
            Assert.That(screen.transform.Find("Floor").gameObject.activeSelf, Is.False);
            Assert.That(screen.transform.Find("Button PAUSE/PauseIcon").GetComponent<UnityEngine.UI.Image>().sprite, Is.Not.Null);
            Assert.That(screen.GetComponentsInChildren(Type.GetType("StickFighter.SkillGestureControl, Assembly-CSharp", true), true), Is.Empty);
            Assert.That(guard.GetComponent(Type.GetType("StickFighter.HeldControl, Assembly-CSharp", true)), Is.Not.Null);
            Assert.That(screen.transform.Find("Skill Direction Selector"), Is.Null);
            Assert.That(screen.transform.Find("Guard five directions"), Is.Null);
            skill.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.That(lastTap, Is.EqualTo(2));
        }

        [TestCase(1600, 900)]
        [TestCase(2340, 900)]
        [TestCase(1600, 1200)]
        public void LocalDuelKeys_UseTwoRowsWithinBothSidesOfTheHud(float width, float height)
        {
            BuildControls("Battle");
            var parent = (RectTransform)screen.transform;
            parent.sizeDelta = new Vector2(width, height);
            for (int playerIndex = 1; playerIndex <= 2; playerIndex++)
            {
                var plate = (RectTransform)parent.Find($"Player {playerIndex} keys");
                var movement = (RectTransform)plate.Find("Movement keys");
                var skill = (RectTransform)plate.Find("Skill 1");
                Assert.That(movement.anchoredPosition.y, Is.GreaterThan(skill.anchoredPosition.y));
                AssertInside(plate, parent);
                foreach (RectTransform label in plate) AssertInside(label, plate);
            }
        }

        private static void AssertInside(RectTransform child, RectTransform parent)
        {
            var corners = new Vector3[4];
            child.GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                var local = parent.InverseTransformPoint(corner);
                Assert.That(local.x, Is.InRange(parent.rect.xMin - .01f, parent.rect.xMax + .01f), child.name);
                Assert.That(local.y, Is.InRange(parent.rect.yMin - .01f, parent.rect.yMax + .01f), child.name);
            }
        }

        [TestCase("Training")]
        [TestCase("Battle")]
        public void InitializeAndKnockout_OnInactiveScreen_DoNotRequireATextRenderer(string screenName)
        {
            Assert.That(host.activeInHierarchy, Is.False);
            Assert.DoesNotThrow(() => BuildControls(screenName));
            var text = screen.transform.Find("KO overlay/KO").GetComponent<TextMeshProUGUI>();
            var sharedMaterial = text.fontSharedMaterial;
            Assert.DoesNotThrow(() => controls.GetType().GetMethod("SetState").Invoke(controls, new object[]
            {
                player, opponent, 1f, "KO", 0f, false
            }));
            Assert.That(text.text, Is.EqualTo("KO"));
            Assert.That(text.isActiveAndEnabled, Is.False);
            Assert.That(text.fontSharedMaterial, Is.SameAs(sharedMaterial),
                "A hidden screen must not create an outline material before TMP Awake.");
        }

        private void BuildControls(string name, int guardSlot = -1)
        {
            screen = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UIReview/Prefabs/" + name + ".prefab"), host.transform, false);
            controls = Add("CombatControls", screen);
            var punch = MoveFactory.Punch();
            var guard = MoveFactory.Guard();
            controls.GetType().GetMethod("Initialize").Invoke(controls, new object[]
            {
                screen.transform, new Action<int>(slot => lastTap = slot),
                new Action<bool>(_ => { }), new Action(() => dashClicks++), new Func<int, MoveDefinition>(slot => slot == guardSlot ? guard : punch),
                new Func<string>(() => "Guard"), new Func<int, string>(_ => "J")
            });
            ((IList)game.GetType().GetField("combatControls", Fields).GetValue(game)).Add(controls);
        }

        private int lastTap = -1;
        private int dashClicks;

        [TestCase("Training")]
        [TestCase("Battle")]
        public void DashButton_DisplaysApprovedKeyAndInvokesSoloDispatch(string name)
        {
            BuildControls(name);
            var button = screen.transform.Find("Button DASH").GetComponent<UnityEngine.UI.Button>();
            Assert.That(button.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("DASH\nLEFT CTRL"));
            button.onClick.Invoke();
            Assert.That(dashClicks, Is.EqualTo(1));
            Refresh();
            Assert.That(button.interactable, Is.False, "An unavailable fighter cannot dash.");
        }

        [TestCase(5f, 1f)]
        [TestCase(2.5f, .5f)]
        [TestCase(0f, 0f)]
        public void DashButton_RevealsFromTheTopAsTheCooldownExpires(float secondsRemaining, float dimmedHeight)
        {
            BuildControls("Training");
            var controller = player.GetComponent("StickmanController");
            Set(player, "controller", controller);
            Set(controller, "dashCooldown", secondsRemaining);
            Refresh();

            var button = screen.transform.Find("Button DASH").GetComponent<UnityEngine.UI.Button>();
            var mask = (RectTransform)button.transform.Find("Cooldown mask");
            Assert.That(mask.anchorMin.y, Is.Zero);
            Assert.That(mask.anchorMax.y, Is.EqualTo(dimmedHeight).Within(.001f));
            Assert.That(mask.gameObject.activeSelf, Is.EqualTo(secondsRemaining > 0f));
            Assert.That(button.image.color.r, Is.EqualTo(1f).Within(.001f));
            Assert.That(button.image.color.a, Is.EqualTo(.91f).Within(.001f));
            Assert.That(button.colors.disabledColor, Is.EqualTo(Color.white));
        }

        [Test]
        public void SkillButtons_ReflectSharedAttackRecoveryWithoutDimmingGuard()
        {
            BuildControls("Battle", guardSlot: 1);
            Set(player, "attack", MoveFactory.Punch());
            Set(player, "profile", AttackProfile.For(MoveKind.Punch));
            Set(player, "duration", .40f);
            Set(player, "elapsed", .25f);
            Refresh();

            var attack = (RectTransform)screen.transform.Find("Button A  /  JAB/Cooldown mask");
            var guard = screen.transform.Find("Button B  /  KICK/Cooldown mask");
            Assert.That(attack.anchorMax.y, Is.EqualTo(.5f).Within(.001f));
            Assert.That(guard.gameObject.activeSelf, Is.False);

            Set(player, "attack", null);
            Set(player, "recovery", 0f);
            Refresh();
            Assert.That(attack.gameObject.activeSelf, Is.False);
        }

        private Component Fighter(string name)
        {
            var fighter = new GameObject(name);
            fighter.transform.SetParent(host.transform, false);
            return Add("PrototypeFighter", fighter);
        }
        private float Width(string path) => ((RectTransform)screen.transform.Find(path)).sizeDelta.x;
        private void Refresh() { game.GetType().GetMethod("RefreshHealth", Fields).Invoke(game, null); }
        private static Component Add(string name, GameObject root) => root.AddComponent(Type.GetType("StickFighter." + name + ", Assembly-CSharp", true));
        private static void Set(Component target, string name, object value) { target.GetType().GetField(name, Fields).SetValue(target, value); }
    }
}
