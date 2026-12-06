using System;
using System.Collections.Generic;
using UnityEngine;

namespace StickFighter
{
    public sealed class PhysicalFighter : MonoBehaviour
    {
        private sealed class Bone
        {
            public JointId joint;
            public Rigidbody2D body, parent;
            public float restAngle;
        }

        private readonly List<Bone> bones = new List<Bone>();
        private readonly List<Rigidbody2D> bodies = new List<Rigidbody2D>();
        private readonly List<Vector2> initialPositions = new List<Vector2>();
        private readonly List<float> initialAngles = new List<float>();
        private readonly AttackContacts contacts = new AttackContacts();
        private Rigidbody2D pelvis;
        private MoveDefinition attack;
        private AttackProfile profile;
        private float elapsed, recovery, moveAxis, jumpLock, stepTime, gaitPhase;
        private int facing = 1, initialFacing = 1;
        private bool grounded, wasGrounded, launched, swingSent;
        private Vector2 spawnPosition;
        private float totalMass;
        private Sprite sprite, headSprite;
        private SpriteRenderer eye;
        private Color color;
        private LayerMask groundMask;

        public int Health { get; private set; } = FighterVitals.MaxHealth;
        public bool Alive => Health > 0;
        public bool IsAttacking => attack != null || recovery > 0f;
        public bool ControlsEnabled { get; set; } = true;
        public bool IsTrainingDummy { get; set; }
        public Vector2 Position => pelvis != null ? pelvis.position : (Vector2)transform.position;
        public event Action<string, Vector2> Feedback;
        public event Action<PhysicalFighter> KnockedOut;
        public event Action<PhysicalFighter> Damaged;
        public event Action<PhysicalFighter, string> Faulted;

        public void Construct(Vector2 spawn, int direction, Color bodyColor, Sprite shape, LayerMask floorMask, Sprite headShape = null)
        {
            if (pelvis != null) throw new InvalidOperationException("Fighter already constructed.");
            if (!Finite(spawn.x) || !Finite(spawn.y) || shape == null)
                throw new ArgumentException("A fighter requires a finite spawn and a body sprite.");
            spawnPosition = spawn;
            facing = direction < 0 ? -1 : 1;
            initialFacing = facing;
            color = bodyColor;
            sprite = shape;
            headSprite = headShape != null ? headShape : shape;
            groundMask = floorMask;
            pelvis = Body("Pelvis", Vector2.zero, Vector2.zero, 0.3f, 1.5f, JointId.Spine, true);
            Rigidbody2D torso = Segment("Torso", Vector2.zero, new Vector2(0, 1.1f), pelvis, JointId.Spine, 0.21f, 2f);
            Segment("Head", new Vector2(0, 1.22f), new Vector2(0, 1.55f), torso, JointId.Neck, 0.58f, 0.7f, true);
            Arm("Left", -1, torso, JointId.LeftShoulder, JointId.LeftElbow);
            Arm("Right", 1, torso, JointId.RightShoulder, JointId.RightElbow);
            Leg("Left", -1, JointId.LeftHip, JointId.LeftKnee, JointId.LeftAnkle);
            Leg("Right", 1, JointId.RightHip, JointId.RightKnee, JointId.RightAnkle);
            var colliders = GetComponentsInChildren<Collider2D>();
            for (int i = 0; i < colliders.Length; i++)
                for (int j = i + 1; j < colliders.Length; j++)
                    Physics2D.IgnoreCollision(colliders[i], colliders[j]);
        }

        private void Arm(string side, int sign, Rigidbody2D torso, JointId shoulder, JointId elbow)
        {
            Vector2 top = new Vector2(0, 1.1f), middle = new Vector2(sign * .22f, .55f);
            Rigidbody2D upper = Segment(side + " Upper Arm", top, middle, torso, shoulder, .15f, .35f);
            Segment(side + " Forearm", middle, new Vector2(sign * .34f, .05f), upper, elbow, .16f, .3f);
        }

        private void Leg(string side, int sign, JointId hip, JointId knee, JointId ankle)
        {
            Vector2 middle = new Vector2(sign * .15f, -.65f), bottom = new Vector2(sign * .20f, -1.30f);
            Rigidbody2D thigh = Segment(side + " Thigh", Vector2.zero, middle, pelvis, hip, .19f, .8f);
            Rigidbody2D shin = Segment(side + " Shin", middle, bottom, thigh, knee, .17f, .6f);
            Segment(side + " Foot", bottom, bottom + new Vector2(.22f, 0), shin, ankle, .17f, .3f);
        }

        private Rigidbody2D Body(string label, Vector2 a, Vector2 b, float width, float mass, JointId joint, bool round)
        {
            a.x *= facing;
            b.x *= facing;
            var part = new GameObject(label, typeof(SpriteRenderer), typeof(Rigidbody2D));
            part.transform.SetParent(transform, false);
            Vector2 center = round && label == "Head" ? b : (a + b) * .5f;
            float angle = round ? 0f : Mathf.Atan2(-(b - a).x, (b - a).y) * Mathf.Rad2Deg;
            float length = Mathf.Max(width, Vector2.Distance(a, b) + width * .5f);
            part.transform.position = spawnPosition + center;
            part.transform.rotation = Quaternion.Euler(0, 0, angle);
            var renderer = part.GetComponent<SpriteRenderer>();
            renderer.sprite = round ? headSprite : sprite;
            renderer.color = color;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = new Vector2(width, round ? width : length);
            renderer.sortingOrder = joint == JointId.LeftShoulder || joint == JointId.LeftElbow ? 1 : 2;
            if (label == "Head")
            {
                eye = new GameObject("Eye", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                eye.transform.SetParent(part.transform, false);
                eye.transform.localPosition = new Vector3(.15f * facing, .06f, -.01f);
                eye.sprite = sprite;
                eye.color = Color.white;
                eye.drawMode = SpriteDrawMode.Sliced;
                eye.size = new Vector2(.075f, .075f);
                eye.sortingOrder = 3;
            }
            if (round) part.AddComponent<CircleCollider2D>().radius = width * .5f;
            else
            {
                var capsule = part.AddComponent<CapsuleCollider2D>();
                capsule.size = new Vector2(width, length);
            }
            var body = part.GetComponent<Rigidbody2D>();
            body.mass = mass;
            body.linearDamping = .35f;
            body.angularDamping = 3f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            part.AddComponent<CombatContact>().Configure(this, joint);
            bodies.Add(body);
            initialPositions.Add(center);
            initialAngles.Add(angle);
            totalMass += mass;
            return body;
        }

        private Rigidbody2D Segment(string label, Vector2 a, Vector2 b, Rigidbody2D parent, JointId id,
            float width, float mass, bool round = false)
        {
            Rigidbody2D body = Body(label, a, b, width, mass, id, round);
            Vector2 anchor = spawnPosition + new Vector2(a.x * facing, a.y);
            var hinge = body.gameObject.AddComponent<HingeJoint2D>();
            hinge.connectedBody = parent;
            hinge.autoConfigureConnectedAnchor = false;
            hinge.anchor = body.transform.InverseTransformPoint(anchor);
            hinge.connectedAnchor = parent.transform.InverseTransformPoint(anchor);
            hinge.enableCollision = false;
            hinge.useLimits = true;
            // Mirror-friendly safety envelope; authored targets have tighter joint-specific limits.
            hinge.limits = new JointAngleLimits2D { min = -175f, max = 175f };
            bones.Add(new Bone { joint = id, body = body, parent = parent,
                restAngle = Mathf.DeltaAngle(parent.rotation, body.rotation) * facing });
            return body;
        }

        public void Move(float axis)
        {
            moveAxis = ControlsEnabled && Alive && Finite(axis) ? Mathf.Clamp(axis, -1, 1) : 0;
            if (Mathf.Abs(moveAxis) > .1f && attack == null) facing = moveAxis > 0 ? 1 : -1;
        }

        public void Face(float x)
        {
            if (Finite(x) && attack == null && Mathf.Abs(x - Position.x) > .1f) facing = x >= Position.x ? 1 : -1;
        }

        public bool Jump()
        {
            if (!ControlsEnabled || !Alive || !grounded || jumpLock > 0f) return false;
            foreach (var body in bodies) body.AddForce(Vector2.up * body.mass * 5.3f, ForceMode2D.Impulse);
            jumpLock = .3f;
            launched = true;
            Feedback?.Invoke("jump", Position + Vector2.down * 1.3f);
            return true;
        }

        public bool Attack(MoveDefinition move)
        {
            if (!ControlsEnabled || !Alive || IsAttacking || MoveValidator.Validate(move) != null) return false;
            attack = MoveFactory.Clone(move);
            profile = AttackProfile.For(attack.kind);
            elapsed = 0;
            swingSent = false;
            contacts.Reset();
            return true;
        }

        private void FixedUpdate()
        {
            if (pelvis != null && RecoverIfInvalid()) return;
            if (pelvis == null || !Alive || !ControlsEnabled) return;
            if (eye != null)
                eye.transform.localPosition = new Vector3(.15f * facing, .06f, -.01f);
            float dt = Time.fixedDeltaTime;
            jumpLock = Mathf.Max(0, jumpLock - dt);
            recovery = Mathf.Max(0, recovery - dt);
            grounded = Physics2D.Raycast(Position, Vector2.down, 1.56f, groundMask);
            if (!grounded && jumpLock <= 0f) launched = true;
            if (grounded && !wasGrounded && launched)
            {
                launched = false;
                Feedback?.Invoke("land", Position + Vector2.down * 1.4f);
            }
            wasGrounded = grounded;
            if (grounded && Mathf.Abs(moveAxis) > .1f)
            {
                gaitPhase = (gaitPhase + dt * Mathf.Abs(moveAxis) * 10f) % (Mathf.PI * 2f);
                stepTime += dt;
                if (stepTime > .32f) { stepTime = 0; Feedback?.Invoke("step", Position + Vector2.down * 1.4f); }
            }
            else stepTime = gaitPhase = 0;
            float horizontal = Mathf.Clamp((moveAxis * 2.7f - pelvis.linearVelocity.x) * totalMass * 9f, -110f, 110f);
            pelvis.AddForce(new Vector2(horizontal, 0));
            if (grounded && jumpLock <= 0f)
            {
                var floor = Physics2D.Raycast(Position, Vector2.down, 1.56f, groundMask);
                float lift = totalMass * -Physics2D.gravity.y + (1.44f - floor.distance) * 300f - pelvis.linearVelocity.y * 55f;
                pelvis.AddForce(Vector2.up * Mathf.Clamp(lift, 0, 240f));
            }
            pelvis.AddTorque(Mathf.Clamp(Mathf.DeltaAngle(pelvis.rotation, 0) * 2f - pelvis.angularVelocity * .13f, -40f, 40f));
            if (attack != null)
            {
                elapsed += dt;
                if (!swingSent && elapsed >= attack.duration * profile.ActiveStart)
                {
                    swingSent = true;
                    Feedback?.Invoke(attack.kind == MoveKind.Punch ? "swing" : "kickswing",
                        Position + new Vector2(facing * .7f, .5f));
                }
                if (elapsed >= attack.duration)
                {
                    recovery = profile.Recovery;
                    attack = null;
                }
            }
            foreach (var bone in bones)
            {
                float offset = attack == null ? LocomotionOffset(bone.joint) : MoveEvaluator.SampleAttack(attack, bone.joint, elapsed);
                float desired = bone.parent.rotation + facing * (bone.restAngle + offset);
                float error = Mathf.DeltaAngle(bone.body.rotation, desired);
                float velocity = bone.body.angularVelocity - bone.parent.angularVelocity;
                float cap = attack == null ? 30f : Mathf.Min(30f, profile.MaxTorque);
                float torque = Mathf.Clamp(error * .85f - velocity * .065f, -cap, cap);
                bone.body.AddTorque(torque);
                bone.parent.AddTorque(-torque * .35f);
            }
        }

        private float LocomotionOffset(JointId joint)
        {
            float phase = Mathf.Sin(gaitPhase);
            switch (joint)
            {
                case JointId.LeftHip: return phase * 12f;
                case JointId.RightHip: return -phase * 12f;
                case JointId.LeftKnee: return -phase * 10f;
                case JointId.RightKnee: return phase * 10f;
                default: return 0f;
            }
        }

        internal void TryHit(PhysicalFighter victim, JointId limb, Vector2 point)
        {
            if (attack == null || victim == null || victim == this || !ControlsEnabled || !victim.ControlsEnabled
                || victim.pelvis == null || !Finite(point.x) || !Finite(point.y)) return;
            MoveKind kind = attack.kind;
            if (profile == null || profile.Damage <= 0 || kind == MoveKind.Guard) return;
            bool strikingLimb = kind == MoveKind.Punch ? limb == JointId.RightElbow
                : limb == JointId.RightKnee || limb == JointId.RightAnkle;
            bool active = elapsed >= attack.duration * profile.ActiveStart && elapsed <= attack.duration * profile.ActiveEnd;
            if (!contacts.Resolve(victim.GetInstanceID(), Alive, victim.Alive, active, strikingLimb,
                Vector2.Distance(Position, victim.Position), profile.MaxRange)) return;
            victim.Health = Mathf.Max(0, victim.Health - profile.Damage);
            victim.Damaged?.Invoke(victim);
            victim.pelvis.AddForce(new Vector2(facing, .2f) * profile.MaxImpulse, ForceMode2D.Impulse);
            Feedback?.Invoke(kind == MoveKind.Kick ? "stronghit" : victim.IsTrainingDummy ? "dummy" : "hit", point);
            if (!victim.IsTrainingDummy) victim.Feedback?.Invoke("hurt", point);
            if (!victim.Alive)
            {
                victim.CancelInput();
                victim.Feedback?.Invoke("ko", point);
                victim.KnockedOut?.Invoke(victim);
            }
        }

        public void CancelInput()
        {
            moveAxis = 0;
            attack = null;
            recovery = 0;
            contacts.Reset();
        }

        public void ResetFighter()
        {
            CancelInput();
            Health = FighterVitals.MaxHealth;
            facing = initialFacing;
            elapsed = jumpLock = stepTime = gaitPhase = 0;
            grounded = wasGrounded = launched = false;
            if (eye != null) eye.transform.localPosition = new Vector3(.15f * facing, .06f, -.01f);
            for (int i = 0; i < bodies.Count; i++)
            {
                bodies[i].position = spawnPosition + initialPositions[i];
                bodies[i].rotation = initialAngles[i];
                bodies[i].linearVelocity = Vector2.zero;
                bodies[i].angularVelocity = 0;
                bodies[i].WakeUp();
            }
        }

        public bool RecoverIfInvalid()
        {
            foreach (var body in bodies)
            {
                Vector2 position = body.position;
                Vector2 velocity = body.linearVelocity;
                bool finite = Finite(position.x) && Finite(position.y) && Finite(body.rotation)
                    && Finite(velocity.x) && Finite(velocity.y) && Finite(body.angularVelocity);
                if (finite && Mathf.Abs(position.x - spawnPosition.x) <= 40f
                    && Mathf.Abs(position.y - spawnPosition.y) <= 30f
                    && velocity.sqrMagnitude <= 10000f && Mathf.Abs(body.angularVelocity) <= 20000f) continue;
                int previousHealth = Health;
                ResetFighter();
                Health = previousHealth;
                ControlsEnabled = false;
                string message = "Physical fighter reset after invalid or escaped motion; physics validation is required.";
                Debug.LogWarning(message, this);
                Faulted?.Invoke(this, message);
                return true;
            }
            return false;
        }

        private static bool Finite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
