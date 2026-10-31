using System;
using UnityEngine;

namespace StickFighter
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(StickmanController))]
    public sealed class PrototypeFighter : MonoBehaviour
    {
        private StickmanController controller;
        private Rigidbody2D body;
        private CapsuleCollider2D capsule;
        private readonly AttackContacts contacts = new AttackContacts();
        private readonly float[] angles = new float[12];
        private Transform[] rig;
        private Vector3[] restPositions, restScales;
        private Quaternion[] restRotations;
        [NonSerialized] private MoveDefinition attack, pending;
        [NonSerialized] private AttackProfile profile;
        private float elapsed, duration, recovery, axis, stepTime;
        private bool authored, swingSent, jumpHeld, jumpPressed, wasGrounded, airborne, controlsEnabled = true;
        private Vector2 spawn, previousStrike;
        public PrototypeFighter Target { private get; set; }
        public bool PlayerInput { get; set; }
        public int Health { get; private set; } = 100;
        public bool Alive => Health > 0;
        public bool IsTrainingDummy { get; set; }
        public Vector2 Position => body.position;
        public event Action<string, Vector2> Feedback;
        public event Action<PrototypeFighter> Damaged, KnockedOut;
        public event Action<PrototypeFighter, string> Faulted;
        public bool ControlsEnabled
        {
            get => controlsEnabled;
            set
            {
                controlsEnabled = value;
                if (controller != null) controller.enabled = value && Alive;
            }
        }

        private void OnEnable()
        {
            controller = GetComponent<StickmanController>();
            body = GetComponent<Rigidbody2D>();
            capsule = GetComponent<CapsuleCollider2D>();
            controller.SkillStarted -= BeginAttack;
            controller.SkillStarted += BeginAttack;
        }

        private void OnDisable()
        {
            if (controller != null) controller.SkillStarted -= BeginAttack;
            CancelInput();
        }

        public void Configure(Vector2 position, int facing, Color color)
        {
            Debug.Assert(GetComponentsInChildren<Rigidbody2D>().Length == 1,
                "Offline gameplay must reuse the prototype's single-body controller, not an articulated replacement.", this);
            spawn = position;
            body.position = position;
            controller.FaceHosted(position.x + facing);
            rig = GetComponentsInChildren<Transform>();
            restPositions = new Vector3[rig.Length]; restScales = new Vector3[rig.Length];
            restRotations = new Quaternion[rig.Length];
            for (int i = 0; i < rig.Length; i++)
            {
                restPositions[i] = rig[i].localPosition;
                restRotations[i] = rig[i].localRotation;
                restScales[i] = rig[i].localScale;
            }
            foreach (var renderer in GetComponentsInChildren<SpriteRenderer>()) renderer.color = color;
        }

        public void Move(float value) { axis = ControlsEnabled && Alive && Finite(value) ? Mathf.Clamp(value, -1, 1) : 0; }
        public void SetJumpHeld(bool value) { jumpHeld = value; }
        public void Face(float x) { if (ControlsEnabled && Alive && Finite(x)) controller.FaceHosted(x); }
        public bool Jump()
        {
            if (!ControlsEnabled || !Alive) return false;
            jumpPressed = true;
            return true;
        }

        public bool Attack(MoveDefinition move)
        {
            if (!ControlsEnabled || !Alive || recovery > 0f || MoveValidator.Validate(move) != null
                || controller.AttackRemaining > .18f) return false;
            pending = MoveFactory.Clone(move);
            if (controller.RequestHostedAttack(pending.kind == MoveKind.Kick, pending.duration)) return true;
            pending = null;
            return false;
        }

        private void BeginAttack(bool kick)
        {
            if (pending == null) return;
            attack = pending; pending = null;
            authored = !MoveFactory.IsUnmodifiedTemplate(attack);
            duration = attack.duration;
            profile = AttackProfile.For(attack.kind);
            contacts.Reset(); elapsed = 0; swingSent = false;
            previousStrike = controller.StrikePoint(kick, authored);
        }

        private void Update()
        {
            if (!Alive || !ControlsEnabled || Time.timeScale == 0) return;
            controller.Drive(axis, jumpHeld, jumpPressed, PlayerInput);
            jumpPressed = false;
            recovery = Mathf.Max(0, recovery - Time.deltaTime);
            if (controller.IsGrounded)
            {
                if (!wasGrounded && airborne) Feedback?.Invoke("land", capsule.bounds.min);
                airborne = false;
                if (Mathf.Abs(body.linearVelocity.x) > .15f)
                {
                    stepTime += Time.deltaTime;
                    if (stepTime > .3f) { stepTime = 0; Feedback?.Invoke("step", capsule.bounds.min); }
                }
                else stepTime = 0;
            }
            else
            {
                if (wasGrounded && body.linearVelocity.y > 0) Feedback?.Invoke("jump", capsule.bounds.min);
                airborne = true;
            }
            wasGrounded = controller.IsGrounded;
            if (attack != null) elapsed += Time.deltaTime;
        }

        private void LateUpdate()
        {
            if (!Alive || !ControlsEnabled || Time.timeScale == 0 || attack == null) return;
            if (profile == null)
            {
                CancelInput();
                return;
            }
            if (authored)
            {
                for (int i = 0; i < angles.Length; i++) angles[i] = MoveEvaluator.Sample(attack, (JointId)i, elapsed);
                float blend = Mathf.Min(elapsed / .06f, (duration - elapsed) / .06f);
                controller.ApplyHostedPose(angles, Mathf.Clamp01(blend));
            }
            Vector2 point = controller.StrikePoint(attack.kind == MoveKind.Kick, authored);
            if (!swingSent && elapsed >= duration * profile.ActiveStart)
            {
                swingSent = true;
                Feedback?.Invoke(attack.kind == MoveKind.Kick ? "kickswing" : "swing", point);
            }
            if (elapsed >= duration * profile.ActiveStart && elapsed <= duration * profile.ActiveEnd) ResolveHit(point);
            previousStrike = point;
            if (attack != null && elapsed >= duration)
            {
                attack = null;
                recovery = profile.Recovery;
            }
        }

        private void ResolveHit(Vector2 point)
        {
            if (Target == null || !Target.Alive || !Target.ControlsEnabled) return;
            int steps = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(previousStrike, point) / .12f), 1, 16);
            for (int i = 0; i <= steps; i++)
            {
                Vector2 sample = Vector2.Lerp(previousStrike, point, i / (float)steps);
                Vector2 contact = Target.capsule.ClosestPoint(sample);
                if (Vector2.Distance(contact, sample) > .16f) continue;
                if (!contacts.Resolve(Target.GetInstanceID(), Alive, Target.Alive, true, true,
                    Vector2.Distance(Position, Target.Position), profile.MaxRange)) return;
                Target.Health = Mathf.Max(0, Target.Health - profile.Damage);
                Target.body.AddForce(new Vector2(Mathf.Sign(Target.Position.x - Position.x), .2f) * profile.MaxImpulse, ForceMode2D.Impulse);
                Target.Damaged?.Invoke(Target);
                Feedback?.Invoke(Target.IsTrainingDummy ? "dummy" : attack.kind == MoveKind.Kick ? "stronghit" : "hit", contact);
                if (!Target.IsTrainingDummy) Target.Feedback?.Invoke("hurt", contact);
                if (!Target.Alive)
                {
                    Target.CancelInput(); Target.ControlsEnabled = false;
                    Target.Feedback?.Invoke("ko", contact);
                    Target.KnockedOut?.Invoke(Target);
                }
                return;
            }
        }

        public void CancelInput()
        {
            axis = 0; jumpHeld = jumpPressed = false;
            attack = pending = null; profile = null;
            elapsed = duration = recovery = 0;
            contacts.Reset();
            if (controller != null) controller.CancelHostedInput();
        }

        public void ResetFighter()
        {
            CancelInput();
            controller.enabled = false;
            for (int i = 0; i < rig.Length; i++)
            {
                if (rig[i] == transform) continue;
                rig[i].localPosition = restPositions[i]; rig[i].localRotation = restRotations[i]; rig[i].localScale = restScales[i];
            }
            Health = 100; elapsed = stepTime = 0; wasGrounded = airborne = false;
            body.position = spawn; body.rotation = 0; body.linearVelocity = Vector2.zero; body.angularVelocity = 0;
            controller.enabled = ControlsEnabled;
        }

        private void FixedUpdate()
        {
            if (!Finite(body.position.x) || !Finite(body.position.y) || !Finite(body.linearVelocity.x)
                || !Finite(body.linearVelocity.y) || Mathf.Abs(body.position.x - spawn.x) > 40 || Mathf.Abs(body.position.y - spawn.y) > 30)
            {
                int previousHealth = Health;
                ResetFighter(); Health = previousHealth; ControlsEnabled = false;
                Faulted?.Invoke(this, "Prototype fighter left the valid arena. Reset the round to continue.");
            }
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
