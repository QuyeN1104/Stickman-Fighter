using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StickFighter.Tests
{
    public sealed class PhysicalFighterTests
    {
        private GameObject root;
        private Texture2D texture;
        private Sprite sprite;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Fighter test");
            texture = new Texture2D(4, 4);
            sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 100);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
        }

        [Test]
        public void Construct_ArticulatesThirteenBodiesWithTwelveHinges()
        {
            var fighter = CreateFighter("Player", Vector2.up * 2f, 1);
            Assert.That(fighter.GetComponentsInChildren<Rigidbody2D>().Length, Is.EqualTo(13));
            var hinges = fighter.GetComponentsInChildren<HingeJoint2D>();
            Assert.That(hinges.Length, Is.EqualTo(12));
            foreach (var hinge in hinges)
            {
                Assert.That(hinge.connectedBody, Is.Not.Null);
                Assert.That(hinge.useLimits, Is.True);
            }
        }

        [Test]
        public void Construct_OppositeFacingMirrorsTheInitialForearm()
        {
            var right = CreateFighter("Right", Vector2.up * 2f, 1);
            var left = CreateFighter("Left", Vector2.up * 2f, -1);
            Vector3 rightArm = right.transform.Find("Right Forearm").position;
            Vector3 leftArm = left.transform.Find("Right Forearm").position;
            Assert.That(rightArm.x, Is.EqualTo(-leftArm.x).Within(.0001f));
            Assert.That(rightArm.y, Is.EqualTo(leftArm.y).Within(.0001f));
        }

        [Test]
        public void RecoverIfInvalid_EscapedBodyCancelsAttackAndReportsFiniteReset()
        {
            Vector2 spawn = Vector2.up * 2f;
            var fighter = CreateFighter("Player", spawn, 1);
            Assert.That(fighter.Attack(MoveFactory.Punch()), Is.True);
            int faults = 0;
            fighter.Faulted += (source, message) => faults++;
            var pelvis = fighter.transform.Find("Pelvis").GetComponent<Rigidbody2D>();
            pelvis.position = new Vector2(100f, 2f);
            pelvis.linearVelocity = new Vector2(4f, 3f);
            pelvis.angularVelocity = 20f;
            LogAssert.Expect(LogType.Warning,
                "Physical fighter reset after invalid or escaped motion; physics validation is required.");

            Assert.That(fighter.RecoverIfInvalid(), Is.True);

            Assert.That(faults, Is.EqualTo(1));
            Assert.That(fighter.Position, Is.EqualTo(spawn));
            Assert.That(fighter.Health, Is.EqualTo(FighterVitals.MaxHealth));
            Assert.That(fighter.ControlsEnabled, Is.False);
            Assert.That(fighter.IsAttacking, Is.False);
            foreach (var body in fighter.GetComponentsInChildren<Rigidbody2D>())
            {
                Assert.That(body.linearVelocity, Is.EqualTo(Vector2.zero));
                Assert.That(body.angularVelocity, Is.Zero);
                Assert.That(float.IsNaN(body.position.x) || float.IsInfinity(body.position.x), Is.False);
                Assert.That(float.IsNaN(body.position.y) || float.IsInfinity(body.position.y), Is.False);
            }
            Assert.That(fighter.RecoverIfInvalid(), Is.False);
        }

        [Test]
        public void ResetFighter_ClearsAttackAndVelocityWithoutEnablingPausedControls()
        {
            var fighter = CreateFighter("Player", Vector2.up * 2f, 1);
            Assert.That(fighter.Attack(MoveFactory.Kick()), Is.True);
            fighter.ControlsEnabled = false;
            foreach (var body in fighter.GetComponentsInChildren<Rigidbody2D>())
            {
                body.linearVelocity = new Vector2(2f, 1f);
                body.angularVelocity = 15f;
            }

            fighter.ResetFighter();

            Assert.That(fighter.IsAttacking, Is.False);
            Assert.That(fighter.ControlsEnabled, Is.False);
            foreach (var body in fighter.GetComponentsInChildren<Rigidbody2D>())
            {
                Assert.That(body.linearVelocity, Is.EqualTo(Vector2.zero));
                Assert.That(body.angularVelocity, Is.Zero);
            }
        }

        private PhysicalFighter CreateFighter(string name, Vector2 spawn, int facing)
        {
            var instance = new GameObject(name);
            instance.transform.SetParent(root.transform);
            var fighter = instance.AddComponent<PhysicalFighter>();
            fighter.Construct(spawn, facing, Color.blue, sprite, 1 << 8);
            return fighter;
        }
    }
}
