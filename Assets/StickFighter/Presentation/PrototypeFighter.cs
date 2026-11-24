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
        private readonly LimbStrikeContacts contacts = new LimbStrikeContacts();
        private readonly float[] angles = new float[12];
        private readonly Vector2[] strikePoints = new Vector2[4];
        private readonly Vector2[] previousStrikePoints = new Vector2[4];
        private readonly Vector2[] previousStrikePoses = new Vector2[4];
        private int previousStrikeCount;
        private float previousStrikeElapsed;
        private Transform[] rig;
        private Vector3[] restPositions, restScales;
        private Quaternion[] restRotations;
        [NonSerialized] private MoveDefinition attack, pending;
        [NonSerialized] private AttackProfile profile;
        private float elapsed, duration, recovery, axis, stepTime;
        private bool authored, pendingAuthored, swingSent, jumpHeld, jumpPressed, wasGrounded, airborne, controlsEnabled = true;
        [Header("Guard and Stamina")]
        [SerializeField] private GuardSettings guardSettings = new GuardSettings();
        private MoveDefinition guardMove, guardSelection;
        private bool guardButtonHeld, guardFromButton, guardStaminaBlocked;
        private float guardElapsed, guardRetry, guardComplexity;
        private bool cinematic;
        public CombatExchange Exchange { private get; set; }
        public event Action<Vector2> PhysicalImpact;
        public GuardSettings GuardProfileSettings => guardSettings ?? new GuardSettings();
        public float RecoveryRate => IsGuarding ? GuardRules.HeldRecovery(guardComplexity, GuardProfileSettings) : GuardProfileSettings.Recovery;
        private readonly float[] guardAngles = new float[12], entryAngles = new float[12];
        public float Stamina { get; private set; } = GuardRules.MaxStamina;
        public bool IsGuarding => guardMove != null;
        public string ActiveGuardName => guardMove == null ? "" : guardMove.name;
        public float LastGuardCost { get; private set; }
        public bool GuardStaminaBlocked => guardButtonHeld && guardStaminaBlocked;
        private Vector2 spawn;
        public PrototypeFighter Target { private get; set; }
        public bool PlayerInput { get; set; }
        public int Health { get; private set; } = 100;
        public bool Alive => Health > 0;
        public bool IsPlayingAuthoredAttack => Alive && attack != null && authored;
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
                if (controller != null) controller.enabled = cinematic || value && Alive || controller.IsKnockedOut;
            }
        }

        private void OnEnable()
        {
            if (guardSettings == null) guardSettings = new GuardSettings();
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

        public void EquipAccessory(string accessoryId, Sprite sprite)
        {
            if (string.IsNullOrEmpty(accessoryId) || sprite == null || rig == null) return;
            if (accessoryId == "acc_headband")
            {
                MountAccessory("Head", sprite, new Vector3(0f, 0.08f, 0f), 0.14f, 12);
            }
            else if (accessoryId == "acc_gloves")
            {
                MountAccessory("Left Elbow", sprite, new Vector3(0f, -0.22f, 0f), 0.11f, 12);
                MountAccessory("Right Elbow", sprite, new Vector3(0f, -0.22f, 0f), 0.11f, 12);
            }
            else if (accessoryId == "acc_belt")
            {
                MountAccessory("Torso", sprite, new Vector3(0f, -0.18f, 0f), 0.14f, 12);
            }
        }

        private void MountAccessory(string boneName, Sprite sprite, Vector3 localOffset, float scale, int sortingOrder)
        {
            Transform target = null;
            for (int i = 0; i < rig.Length; i++)
            {
                if (rig[i].name.Equals(boneName, StringComparison.OrdinalIgnoreCase))
                {
                    target = rig[i];
                    break;
                }
            }
            if (target == null) return;
            var existing = target.Find("Accessory_" + boneName);
            if (existing != null) Destroy(existing.gameObject);
            var obj = new GameObject("Accessory_" + boneName);
            obj.transform.SetParent(target, false);
            obj.transform.localPosition = localOffset;
            obj.transform.localScale = Vector3.one * scale;
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
        }

        public void Move(float value) { axis = ControlsEnabled && Alive && Finite(value) ? Mathf.Clamp(value, -1, 1) : 0; }
        public void SetJumpHeld(bool value) { jumpHeld = value; }
        public void Face(float x) { if (ControlsEnabled && Alive && Finite(x)) controller.FaceHosted(x); }
        public bool Jump()
        {
            if (!ControlsEnabled || !Alive || controller.IsHitReacting) return false;
            jumpPressed = true;
            return true;
        }

        public bool Attack(MoveDefinition move) => QueueAttack(move, false);

        public bool AttackAuthored(MoveDefinition move) => QueueAttack(move, true);

        private bool QueueAttack(MoveDefinition move, bool playKeyframes)
        {
            if (move != null && move.kind == MoveKind.Guard) return StartGuard(move, false);
            if (!ControlsEnabled || !Alive || controller.IsHitReacting || recovery > 0f || MoveValidator.Validate(move) != null
                || controller.AttackRemaining > .18f || Stamina < AttackProfile.For(move.kind).StaminaCost) return false;
            if (IsGuarding) EndGuard();
            pending = MoveFactory.Clone(move);
            pendingAuthored = playKeyframes;
            // Read current keys/touch intent even when attack precedes this component's Update.
            controller.Drive(axis, jumpHeld, jumpPressed, PlayerInput);
            if (controller.RequestHostedAttack(pending.kind == MoveKind.Kick, pending.duration)) return true;
            pending = null;
            pendingAuthored = false;
            return false;
        }

        public void SetGuardHeld(bool held, MoveDefinition move = null)
        {
            guardButtonHeld = held; guardStaminaBlocked = false;
            if (!held) { if (guardFromButton) EndGuard(); return; }
            if (!Alive || !ControlsEnabled) { guardButtonHeld = false; return; }
            guardSelection = move ?? guardSelection ?? MoveFactory.Guard();
            if (IsGuarding && GuardRules.SameMotion(guardMove, guardSelection))
            { guardFromButton = true; return; }
            if (!StartGuard(guardSelection, true)) guardRetry = .04f;
        }

        private bool StartGuard(MoveDefinition move, bool held)
        {
            guardStaminaBlocked = false;
            if (!Alive || !ControlsEnabled || controller.IsHitReacting || move == null || move.kind != MoveKind.Guard
                || MoveValidator.Validate(move) != null) return false;
            if (IsGuarding && GuardRules.SameMotion(guardMove, move)) return true;
            controller.GetHostedAngles(entryAngles);
            float cost = GuardRules.Cost(move, controller.Proportions, entryAngles, guardSettings);
            guardStaminaBlocked = Finite(cost) && cost > Stamina;
            if (!Finite(cost) || guardStaminaBlocked) return false;
            var snapshot = MoveFactory.Clone(move);
            float complexity = GuardRules.Complexity(snapshot, controller.Proportions);
            if (!Finite(complexity)) return false;
            attack = pending = null; pendingAuthored = false; profile = null; contacts.Reset(); previousStrikeCount = 0;
            elapsed = duration = recovery = 0f;
            controller.CancelHostedInput();
            guardMove = snapshot; guardSelection = snapshot; guardFromButton = guardButtonHeld = held;
            guardElapsed = 0f; guardComplexity = complexity; LastGuardCost = cost;
            Stamina = Mathf.Max(0f, Stamina - cost);
            controller.HostedGuarding = true;
            return true;
        }

        private void EndGuard()
        {
            guardMove = null; guardElapsed = 0f; guardComplexity = 0f; guardFromButton = false;
            if (controller != null) controller.HostedGuarding = false;
        }

        public void SetCinematic(bool value)
        {
            cinematic = value;
            if (value)
            {
                if (IsPlayingAuthoredAttack)
                {
                    CancelPendingInput();
                    controller.CancelHostedInput(true);
                }
                else CancelInput();
            }
            ControlsEnabled = !value && Alive;
        }

        private void BeginAttack(bool kick)
        {
            if (pending == null) return;
            var nextProfile = AttackProfile.For(pending.kind);
            if (Stamina < nextProfile.StaminaCost)
            {
                pending = null;
                pendingAuthored = false;
                controller.CancelHostedInput();
                return;
            }
            // Spend once when the buffered move actually starts, even if every strike misses.
            Stamina = Mathf.Max(0f, Stamina - nextProfile.StaminaCost);
            attack = pending; pending = null;
            authored = pendingAuthored || !MoveFactory.IsUnmodifiedTemplate(attack);
            pendingAuthored = false;
            controller.SetHostedAuthoredAttack(authored);
            duration = attack.duration;
            profile = nextProfile;
            contacts.Reset(); elapsed = recovery = 0f; swingSent = false;
            // The first authored sample comes from keyframe zero, never the preceding native pose.
            previousStrikeCount = authored ? 0 : controller.GetHostedStrikePoints(kick, false, previousStrikePoints);
            previousStrikeElapsed = 0f;
            for (int i = 0; i < previousStrikeCount; i++)
                previousStrikePoses[i] = transform.InverseTransformPoint(previousStrikePoints[i]);
        }

        private void Update()
        {
            if (!Alive || Time.timeScale == 0) return;
            if (!ControlsEnabled)
            {
                if (cinematic && IsPlayingAuthoredAttack) AdvanceAttack();
                return;
            }
            Stamina = GuardRules.Recover(Stamina, IsGuarding, Time.deltaTime, guardSettings, guardComplexity);
            if (guardMove != null)
            {
                guardElapsed += Time.deltaTime;
                if (!guardFromButton && guardElapsed >= guardMove.duration) EndGuard();
            }
            guardRetry = Mathf.Max(0f, guardRetry - Time.unscaledDeltaTime);
            if (guardButtonHeld && (!IsGuarding || !GuardRules.SameMotion(guardMove, guardSelection)) && attack == null && !controller.IsHitReacting && guardRetry <= 0f)
            {
                var selection = guardSelection ?? MoveFactory.Guard();
                if (!StartGuard(selection, true)) guardRetry = .04f;
            }
            controller.HostedGuarding = IsGuarding;
            controller.Drive(axis, jumpHeld, jumpPressed, PlayerInput);
            jumpPressed = false;
            recovery = Mathf.Max(0, recovery - Time.deltaTime);
            if (controller.IsGrounded)
            {
                if (!wasGrounded && airborne) Feedback?.Invoke("land", capsule.bounds.min);
                airborne = false;
                if (!controller.IsHitReacting && Mathf.Abs(body.linearVelocity.x) > .15f)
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
            if (attack != null) AdvanceAttack();
        }

        private void AdvanceAttack()
        {
            if (!authored) elapsed += Time.deltaTime;
            else if (previousStrikeCount > 0) elapsed = Mathf.Min(duration, elapsed + Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (!Alive || Time.timeScale == 0 || (!ControlsEnabled && !(cinematic && IsPlayingAuthoredAttack))) return;
            if (guardMove != null)
            {
                float entry = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(guardElapsed / .08f));
                for (int i = 0; i < guardAngles.Length; i++)
                    guardAngles[i] = Mathf.LerpAngle(entryAngles[i], MoveEvaluator.Sample(guardMove, (JointId)i,
                        Mathf.Min(guardElapsed, guardMove.duration)), entry);
                controller.ApplyHostedPose(guardAngles, 1f);
            }
            if (attack != null && profile != null && authored)
            {
                for (int i = 0; i < angles.Length; i++) angles[i] = MoveEvaluator.Sample(attack, (JointId)i, elapsed);
                controller.ApplyHostedPose(angles, 1f);
            }
            if (Exchange != null) { Exchange.Sample(this); return; }
            CollectContacts();
            FinishAttackFrame();
        }

        internal void CollectContacts()
        {
            if (attack == null) return;
            if (profile == null) { CancelInput(); return; }
            int count = controller.GetHostedStrikePoints(attack.kind == MoveKind.Kick, authored, strikePoints);
            if (ControlsEnabled && elapsed >= duration * profile.ActiveStart) EmitSwing(attack.kind, strikePoints[0]);
            ResolveHits(count);
        }

        internal void FinishAttackFrame()
        {
            if (attack == null) return;
            if (elapsed >= duration)
            {
                attack = null;
                recovery = profile.Recovery;
                controller.SetHostedAuthoredAttack(false);
                return;
            }
            if (!authored && attack.kind == MoveKind.Kick && Target != null)
                controller.ConstrainHostedKick(Target.capsule, Target.controller);
        }

        private void EmitSwing(MoveKind kind, Vector2 point)
        {
            if (swingSent) return;
            swingSent = true;
            Feedback?.Invoke(kind == MoveKind.Kick ? "kickswing" : "swing", point);
        }

        private void ResolveHits(int count)
        {
            float step = Mathf.Max(.0001f, elapsed - previousStrikeElapsed);
            bool hasPrevious = previousStrikeCount == count;
            for (int i = 0; i < count && attack != null; i++)
            {
                Vector2 point = strikePoints[i];
                Vector2 from = hasPrevious ? previousStrikePoints[i] : point;
                Vector2 localPoint = transform.InverseTransformPoint(point);
                float speed = hasPrevious ? (localPoint - previousStrikePoses[i]).magnitude / step : 0f;
                previousStrikePoses[i] = localPoint;
                ResolveHit(i, from, point, localPoint, speed);
            }
            if (attack == null) return;
            // Cache the same points used for hit detection, before the native kick correction.
            Array.Copy(strikePoints, previousStrikePoints, count);
            previousStrikeCount = count;
            previousStrikeElapsed = elapsed;
        }

        private void ResolveHit(int limb, Vector2 from, Vector2 point, Vector2 localPoint, float speed)
        {
            if (!ControlsEnabled || attack == null || profile == null || Target == null || Target == this
                || !Target.Alive || !Target.ControlsEnabled) return;
            Vector2 contact;
            HurtRegion region = HurtRegion.Body;
            bool touching = Target.controller.HasHurtRig
                ? Target.controller.TryBodyContact(from, point, controller.Proportions.Width * .5f, out contact, out region, out _)
                : controller.TryHostedContact(from, point, Target.capsule, .16f, out _, out contact);
            if (!Alive || !contacts.Resolve(Target.GetInstanceID(), limb, touching, localPoint, elapsed, speed, authored)) return;
            var victim = Target;
            bool protectedHit = victim.IsGuarding && region != HurtRegion.Head;
            int damage = GuardRules.Damage(profile.DamageAt(region, speed), victim.IsGuarding, region, victim.guardSettings);
            var hit = new CombatHit(this, victim,
                damage, profile.MaxImpulse * Mathf.Min(1.45f, damage / (float)profile.Damage),
                ImpactMotion.Direction(point - from, victim.Position - Position), contact, protectedHit, attack.kind == MoveKind.Kick);
            EmitSwing(attack.kind, contact);
            if (Exchange != null) Exchange.Enqueue(hit);
            else if (victim.ApplyHit(hit)) victim.PublishHit(hit, !victim.Alive);
        }

        internal bool ApplyHit(CombatHit hit)
        {
            if (!Alive) return false;
            Health = Mathf.Max(0, Health - hit.Damage);
            bool keepAuthoredAttack = IsPlayingAuthoredAttack;
            if (!hit.Protected || !Alive)
            {
                bool held = guardButtonHeld;
                var selection = guardSelection;
                if (keepAuthoredAttack) CancelPendingInput();
                else CancelInput();
                if (Alive) { guardButtonHeld = held; guardSelection = selection; }
            }
            controller.ReceiveDirectionalImpact(hit.Damage, hit.Impulse, hit.Direction, !Alive, keepAuthoredAttack);
            controller.HostedGuarding = IsGuarding;
            if (!Alive) controlsEnabled = false;
            return true;
        }

        internal void PublishHit(CombatHit hit, bool knockout)
        {
            Damaged?.Invoke(this);
            hit.Attacker.Feedback?.Invoke(IsTrainingDummy ? "dummy" : hit.Kick ? "stronghit" : "hit", hit.Contact);
            if (!IsTrainingDummy && !hit.Protected) Feedback?.Invoke("hurt", hit.Contact);
            if (knockout)
            {
                Feedback?.Invoke("ko", hit.Contact);
                KnockedOut?.Invoke(this);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!Alive || !ControlsEnabled || collision.relativeVelocity.sqrMagnitude < 4f || collision.contactCount == 0) return;
            PhysicalImpact?.Invoke(collision.GetContact(0).point);
        }

        public void CancelInput()
        {
            CancelPendingInput();
            attack = null; profile = null;
            elapsed = duration = recovery = 0;
            previousStrikeCount = 0;
            contacts.Reset();
            if (controller != null) controller.CancelHostedInput();
        }

        private void CancelPendingInput()
        {
            axis = 0; jumpHeld = jumpPressed = false;
            guardButtonHeld = false; guardStaminaBlocked = false; guardRetry = 0f; EndGuard();
            pending = null; pendingAuthored = false;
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
            Health = 100; Stamina = GuardRules.MaxStamina; cinematic = false; LastGuardCost = 0f; elapsed = stepTime = 0; wasGrounded = airborne = false;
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
