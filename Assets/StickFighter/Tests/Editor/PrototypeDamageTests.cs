using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace StickFighter.Tests
{
    public sealed class PrototypeDamageTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly Vector2 Origin = new Vector2(2000f, 2000f);
        private GameObject attackerRoot, victimRoot, hurtboxRoot;
        private Component attacker, victim, controller;
        private Transform leftFoot, rightFoot;
        private Transform leftWrist, rightWrist;
        private CapsuleCollider2D hurtbox;
        private float previousTimeScale;

        [SetUp]
        public void SetUp()
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            attackerRoot = CreateFighter("Contact attacker", Origin, out attacker);
            victimRoot = CreateFighter("Contact victim", Origin + Vector2.right * 4f, out victim);
            controller = attackerRoot.GetComponent("StickmanController");
            var visual = new GameObject("Visual").transform;
            visual.SetParent(attackerRoot.transform, false);
            var leftKnee = new GameObject("Left Knee").transform;
            var rightKnee = new GameObject("Right Knee").transform;
            leftKnee.SetParent(visual, false); rightKnee.SetParent(visual, false);
            leftFoot = new GameObject("Tip").transform;
            rightFoot = new GameObject("Tip").transform;
            leftFoot.SetParent(leftKnee, false); rightFoot.SetParent(rightKnee, false);
            Set(controller, "leftKnee", leftKnee); Set(controller, "rightKnee", rightKnee);
            leftFoot.localPosition = new Vector3(-0.5f, -1f, 0f);
            rightFoot.localPosition = new Vector3(0.5f, -1f, 0f);
            Set(controller, "visual", visual);
            Set(controller, "leftSole", leftFoot);
            Set(controller, "rightSole", rightFoot);
            leftWrist = new GameObject("Left wrist").transform;
            rightWrist = new GameObject("Right wrist").transform;
            leftWrist.SetParent(visual, false); rightWrist.SetParent(visual, false);
            Set(controller, "leftWrist", leftWrist); Set(controller, "rightWrist", rightWrist);

            // Separate active query geometry avoids running a controller or physics simulation.
            hurtboxRoot = new GameObject("Opponent hurtbox");
            hurtboxRoot.transform.position = Origin + Vector2.right * 4f;
            hurtbox = hurtboxRoot.AddComponent<CapsuleCollider2D>();
            hurtbox.size = new Vector2(0.65f, 2.5f);
            Set(victim, "capsule", hurtbox);
            attacker.GetType().GetProperty("Target").SetValue(attacker, victim);
            Physics2D.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            Call(attacker, "OnDisable");
            Call(victim, "OnDisable");
            UnityEngine.Object.DestroyImmediate(attackerRoot);
            UnityEngine.Object.DestroyImmediate(victimRoot);
            UnityEngine.Object.DestroyImmediate(hurtboxRoot);
            Time.timeScale = previousTimeScale;
        }

        [TestCase(12, false, false, false, "hit")]
        [TestCase(15, false, false, false, "strongpunch")]
        [TestCase(22, true, false, false, "stronghit")]
        [TestCase(22, true, false, true, "stronghit")]
        [TestCase(12, false, false, true, "dummy")]
        [TestCase(22, true, true, false, "block")]
        public void ImpactFeedback_UsesTheStrikeAndGuardSpecificClip(int damage, bool kick, bool guarded, bool dummy, string expected)
        {
            victim.GetType().GetProperty("IsTrainingDummy").SetValue(victim, dummy);
            var hitType = Type.GetType("StickFighter.CombatHit, Assembly-CSharp", true);
            var hit = Activator.CreateInstance(hitType, attacker, victim, damage, 0f, Vector2.zero, Vector2.zero, guarded, kick);
            string received = null;
            attacker.GetType().GetEvent("Feedback").AddEventHandler(attacker,
                new Action<string, Vector2>((cue, _) => received = cue));
            Call(victim, "PublishHit", hit, false);
            Assert.That(received, Is.EqualTo(expected));
        }

        [TestCase(0.01f)]
        [TestCase(0.69f)]
        public void CustomLeftFoot_ContactOutsideOldTimingAndBodyRange_DamagesImmediately(float elapsed)
        {
            Begin(true);
            Set(attacker, "elapsed", elapsed);
            leftFoot.position = hurtbox.bounds.center + Vector3.left * 0.38f;
            Resolve();
            int remaining = Health();
            Assert.That(remaining, Is.LessThan(FighterVitals.MaxHealth));
            Resolve();
            Assert.That(Health(), Is.EqualTo(remaining), "Continuous contact shares one hit.");
        }

        [Test]
        public void NativeKick_IgnoresNonStrikingFootButAcceptsStrikingFoot()
        {
            Begin(false);
            leftFoot.position = hurtbox.bounds.center + Vector3.left * 0.38f;
            Resolve();
            Assert.That(Health(), Is.EqualTo(FighterVitals.MaxHealth));
            rightFoot.position = leftFoot.position;
            Resolve();
            Assert.That(Health(), Is.EqualTo(FighterVitals.MaxHealth - 30));
        }

        [Test]
        public void FootlessKick_RemovedHeelDoesNotCauseAnInvisibleHit()
        {
            rightFoot.position = hurtbox.bounds.center + Vector3.right * 0.6f;
            Begin(false);
            Resolve();
            Assert.That(Health(), Is.EqualTo(FighterVitals.MaxHealth));
        }

        [Test]
        public void NoFootContact_DoesNotDamageAndCancelDisablesContact()
        {
            Begin(true);
            Resolve();
            Assert.That(Health(), Is.EqualTo(FighterVitals.MaxHealth));
            Call(attacker, "CancelInput");
            leftFoot.position = hurtbox.bounds.center;
            Resolve();
            Assert.That(Health(), Is.EqualTo(FighterVitals.MaxHealth));
        }

        [Test]
        public void NewMove_CanDamagePreviouslyHitOpponentAgain()
        {
            for (int strike = 0; strike < 2; strike++)
            {
                leftFoot.position = Origin;
                Begin(true);
                leftFoot.position = hurtbox.bounds.center + Vector3.left * 0.38f;
                Resolve();
            }
            Assert.That(Health(), Is.EqualTo(FighterVitals.MaxHealth - 60));
        }

        [Test]
        public void AuthoredPunch_BothHandsCanHitDuringTheSameMove()
        {
            var move = MoveFactory.Punch();
            move.tracks.Find(track => track.joint == JointId.LeftShoulder).keys[2].angle = 90f;
            Set(attacker, "pending", move);
            Call(attacker, "BeginAttack", false);
            Resolve(false);
            var near = hurtbox.bounds.center + Vector3.left * .38f + Vector3.up * FighterProportions.HandCenterOffset;
            rightWrist.position = near;
            Set(attacker, "elapsed", .1f);
            Resolve(false);
            Assert.That(Health(), Is.EqualTo(FighterVitals.MaxHealth - 16));
            leftWrist.position = near;
            Set(attacker, "elapsed", .3f);
            Resolve(false);
            Assert.That(Health(), Is.EqualTo(FighterVitals.MaxHealth - 32));
            Resolve(false);
            Assert.That(Health(), Is.EqualTo(FighterVitals.MaxHealth - 32));
            Assert.That((int)attacker.GetType().GetProperty("Health").GetValue(attacker), Is.EqualTo(FighterVitals.MaxHealth));
        }

        [Test]
        public void AuthoredPunch_InitialOverlapHitsWhenTheHandMoves_OnlyOnceWhileTouching()
        {
            var move = MoveFactory.Punch();
            rightWrist.position = hurtbox.bounds.center;
            Set(attacker, "pending", move);
            Set(attacker, "pendingAuthored", true);
            Call(attacker, "BeginAttack", false);
            Resolve(false);
            Assert.That(Health(), Is.EqualTo(FighterVitals.MaxHealth));

            rightWrist.position += Vector3.up * .08f;
            Set(attacker, "elapsed", .1f);
            Resolve(false);
            int afterHit = Health();
            Assert.That(afterHit, Is.LessThan(FighterVitals.MaxHealth));

            rightWrist.position += Vector3.up * .08f;
            Set(attacker, "elapsed", .2f);
            Resolve(false);
            Assert.That(Health(), Is.EqualTo(afterHit));
        }

        [TestCase(4f, 1f, false)]
        [TestCase(.82f, 1f, true)]
        [TestCase(.82f, -1f, true)]
        [TestCase(.25f, 1f, true)]
        public void PowerPunch_ContactResolvesWithoutRetractingTheArms(float distance, float facing, bool expectedHit)
        {
            var visual = leftWrist.parent;
            var joints = PreparePoseRig();
            var exchange = attackerRoot.AddComponent(Type.GetType("StickFighter.CombatExchange, Assembly-CSharp", true));
            attacker.GetType().GetProperty("Exchange").SetValue(attacker, exchange);
            visual.localScale = new Vector3(facing, 1f, 1f);
            hurtboxRoot.transform.position = Origin + Vector2.right * (distance * facing);
            Physics2D.SyncTransforms();
            Set(attacker, "pending", MoveFactory.Punch());
            Call(attacker, "BeginAttack", false);

            var shoulder = joints[(int)JointId.RightShoulder];
            var elbow = joints[(int)JointId.RightElbow];
            foreach (var frame in new[] { (Time: .17f, Shoulder: 90f, Elbow: 0f),
                (Time: .35f, Shoulder: 65f, Elbow: 30f), (Time: .60f, Shoulder: 30f, Elbow: 90f) })
            {
                var shoulderPose = Quaternion.Euler(0f, 0f, frame.Shoulder);
                var elbowPose = Quaternion.Euler(0f, 0f, frame.Elbow);
                shoulder.localRotation = shoulderPose;
                elbow.localRotation = elbowPose;
                Set(attacker, "elapsed", frame.Time);
                Call(attacker, "LateUpdate");
                Call(exchange, "LateUpdate");
                Assert.That(Quaternion.Angle(shoulder.localRotation, shoulderPose), Is.LessThan(.05f));
                Assert.That(Quaternion.Angle(elbow.localRotation, elbowPose), Is.LessThan(.05f));
            }
            Assert.That(Health() < FighterVitals.MaxHealth, Is.EqualTo(expectedHit));
        }

        [TestCase(MoveKind.Punch, 4f)]
        [TestCase(MoveKind.Punch, .6f)]
        [TestCase(MoveKind.Punch, 0f)]
        [TestCase(MoveKind.Kick, 4f)]
        [TestCase(MoveKind.Kick, .6f)]
        [TestCase(MoveKind.Kick, 0f)]
        public void AuthoredPose_MatchesTheSameKeysAtEveryOpponentDistance(MoveKind kind, float distance)
        {
            var channels = PreparePoseRig();
            var exchange = attackerRoot.AddComponent(Type.GetType("StickFighter.CombatExchange, Assembly-CSharp", true));
            attacker.GetType().GetProperty("Exchange").SetValue(attacker, exchange);
            hurtboxRoot.transform.position = Origin + Vector2.right * distance;
            Physics2D.SyncTransforms();
            var move = kind == MoveKind.Kick ? MoveFactory.Kick() : MoveFactory.Punch();
            move.tracks.Find(track => track.joint == JointId.LeftShoulder).keys[4].angle = 55f;
            Set(attacker, "pending", move);
            Set(attacker, "pendingAuthored", true);
            Call(attacker, "BeginAttack", kind == MoveKind.Kick);

            var actual = new float[channels.Length];
            foreach (float time in new[] { 0f, .1f, move.duration * .5f, move.duration - .02f, move.duration })
            {
                foreach (var joint in channels) joint.localRotation = Quaternion.Euler(0f, 0f, -17f);
                Set(attacker, "elapsed", time);
                Call(attacker, "LateUpdate");
                Call(exchange, "LateUpdate");
                controller.GetType().GetMethod("GetHostedAngles").Invoke(controller, new object[] { actual });
                for (int i = 0; i < actual.Length; i++)
                    Assert.That(actual[i], Is.EqualTo(MoveEvaluator.SampleAttack(move, (JointId)i, time)).Within(.01f),
                        $"{(JointId)i} at {time}s, distance {distance}");
            }
            Assert.That(attacker.GetType().GetProperty("IsPlayingAuthoredAttack").GetValue(attacker), Is.False);
        }

        [Test]
        public void AuthoredPose_CounterhitAndCinematicKeepTheFinalRecoveryKey()
        {
            var channels = PreparePoseRig();
            var move = MoveFactory.Punch();
            move.tracks.Find(track => track.joint == JointId.LeftElbow).keys[4].angle = 65f;
            Set(attacker, "pending", move);
            Call(attacker, "BeginAttack", false);
            Set(attacker, "elapsed", .2f);
            Call(attacker, "LateUpdate");

            var hitType = Type.GetType("StickFighter.CombatHit, Assembly-CSharp", true);
            var hit = Activator.CreateInstance(hitType, victim, attacker, 15, 3f, Vector2.left, Origin, false, false);
            Call(attacker, "ApplyHit", hit);
            Assert.That(attacker.GetType().GetProperty("Health").GetValue(attacker), Is.EqualTo(185));
            attacker.GetType().GetMethod("SetCinematic").Invoke(attacker, new object[] { true });
            Assert.That(attacker.GetType().GetProperty("IsPlayingAuthoredAttack").GetValue(attacker), Is.True);

            Set(attacker, "elapsed", move.duration);
            Call(attacker, "LateUpdate");

            Assert.That(channels[(int)JointId.LeftElbow].localEulerAngles.z, Is.EqualTo(65f).Within(.01f));
            Assert.That(attacker.GetType().GetProperty("IsPlayingAuthoredAttack").GetValue(attacker), Is.False);
        }

        [Test]
        public void Exchange_AppliesBothLethalContactsBeforePublishingAnyKO()
        {
            var exchangeRoot = new GameObject("Queued exchange"); exchangeRoot.SetActive(false);
            float previousScale = Time.timeScale;
            try
            {
                Time.timeScale = 1;
                var exchangeType = Type.GetType("StickFighter.CombatExchange, Assembly-CSharp", true);
                var hitType = Type.GetType("StickFighter.CombatHit, Assembly-CSharp", true);
                var exchange = exchangeRoot.AddComponent(exchangeType);
                Set(attacker, "<Health>k__BackingField", 12); Set(victim, "<Health>k__BackingField", 12);
                int notifications = 0;
                Action<object> observe = _ =>
                {
                    notifications++;
                    Assert.That(Health(), Is.Zero);
                    Assert.That((int)attacker.GetType().GetProperty("Health").GetValue(attacker), Is.Zero);
                };
                attacker.GetType().GetEvent("KnockedOut").AddEventHandler(attacker, observe);
                victim.GetType().GetEvent("KnockedOut").AddEventHandler(victim, observe);
                var first = Activator.CreateInstance(hitType, attacker, victim, 18, 4.5f, Vector2.right, Origin, false, true);
                var second = Activator.CreateInstance(hitType, victim, attacker, 18, 4.5f, Vector2.left, Origin, false, true);
                exchangeType.GetMethod("Enqueue").Invoke(exchange, new[] { first });
                exchangeType.GetMethod("Enqueue").Invoke(exchange, new[] { second });
                exchangeType.GetMethod("Enqueue").Invoke(exchange, new[] { first });
                Call(exchange, "LateUpdate");
                Assert.That(notifications, Is.EqualTo(2));
            }
            finally { Time.timeScale = previousScale; UnityEngine.Object.DestroyImmediate(exchangeRoot); }
        }

        private void Begin(bool authored)
        {
            var move = MoveFactory.Kick();
            if (authored) move.tracks.Find(track => track.joint == JointId.LeftHip).keys[2].angle = 90f;
            Set(attacker, "pending", move);
            Call(attacker, "BeginAttack", true);
            if (authored) Resolve();
        }

        private void Resolve(bool kick = true)
        {
            Physics2D.SyncTransforms();
            var points = (Vector2[])attacker.GetType().GetField("strikePoints", Fields).GetValue(attacker);
            bool authored = (bool)attacker.GetType().GetField("authored", Fields).GetValue(attacker);
            int count = (int)controller.GetType().GetMethod("GetHostedStrikePoints").Invoke(controller,
                new object[] { kick, authored, points });
            Call(attacker, "ResolveHits", count);
        }

        private int Health() => (int)victim.GetType().GetProperty("Health").GetValue(victim);

        private Transform[] PreparePoseRig()
        {
            var visual = leftWrist.parent;
            var hips = AddJoint("Hips", visual);
            var spine = AddJoint("Spine", hips);
            var chest = AddJoint("Chest", spine);
            var leftArm = AddJoint("Left shoulder", chest);
            var rightArm = AddJoint("Right shoulder", chest);
            var leftElbow = AddJoint("Left elbow", leftArm);
            var rightElbow = AddJoint("Right elbow", rightArm);
            leftWrist.SetParent(leftElbow, false);
            rightWrist.SetParent(rightElbow, false);
            leftWrist.localPosition = rightWrist.localPosition = Vector3.down * .46f;
            leftElbow.localPosition = rightElbow.localPosition = Vector3.down * .58f;
            AddJoint("Tip", leftElbow).localPosition = leftWrist.localPosition;
            AddJoint("Tip", rightElbow).localPosition = rightWrist.localPosition;
            var leftHip = AddJoint("Left hip", hips);
            var rightHip = AddJoint("Right hip", hips);
            leftFoot.parent.SetParent(leftHip, false);
            rightFoot.parent.SetParent(rightHip, false);
            var leftSole = AddJoint("Left sole", visual);
            var rightSole = AddJoint("Right sole", visual);
            var channels = new[] { spine, AddJoint("Neck", chest), leftArm, leftElbow, rightArm, rightElbow,
                leftHip, leftFoot.parent, leftSole, rightHip, rightFoot.parent, rightSole };
            Set(controller, "externalControl", true);
            Set(controller, "bodyCollider", attacker.GetComponent<CapsuleCollider2D>());
            Set(controller, "hips", hips); Set(controller, "chest", chest);
            Set(controller, "leftArm", leftArm); Set(controller, "rightArm", rightArm);
            Set(controller, "leftElbow", leftElbow); Set(controller, "rightElbow", rightElbow);
            Set(controller, "leftLeg", leftHip); Set(controller, "rightLeg", rightHip);
            Set(controller, "leftSole", leftSole); Set(controller, "rightSole", rightSole);
            Set(controller, "poseChannels", channels);
            var rest = new Quaternion[channels.Length];
            for (int i = 0; i < rest.Length; i++) rest[i] = Quaternion.identity;
            Set(controller, "restRotations", rest);
            return channels;
        }

        private static Transform AddJoint(string name, Transform parent)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            return joint;
        }

        private static GameObject CreateFighter(string name, Vector2 position, out Component fighter)
        {
            var root = new GameObject(name);
            root.SetActive(false);
            fighter = root.AddComponent(Type.GetType("StickFighter.PrototypeFighter, Assembly-CSharp", true));
            root.transform.position = position;
            root.GetComponent<Rigidbody2D>().position = position;
            Call(fighter, "OnEnable");
            return root;
        }

        private static void Set(Component component, string name, object value)
        {
            component.GetType().GetField(name, Fields).SetValue(component, value);
        }

        private static void Call(Component component, string name, params object[] args)
        {
            component.GetType().GetMethod(name, Fields).Invoke(component, args);
        }
    }
}
