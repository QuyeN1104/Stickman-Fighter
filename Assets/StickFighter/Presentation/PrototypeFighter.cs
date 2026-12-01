using System;
using UnityEngine;

namespace StickFighter
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(StickmanController))]
    public sealed partial class PrototypeFighter : MonoBehaviour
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
        private bool dashEffectActive;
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
        // Also read the prototype's shared movement and jump actions.
        public bool PlayerInput { get; set; }
        public int Health { get; private set; } = FighterVitals.MaxHealth;
        public bool Alive => Health > 0;
        public bool IsAttacking => Alive && (attack != null || pending != null);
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

        public void Move(float value) { axis = ControlsEnabled && Alive && Finite(value) ? Mathf.Clamp(value, -1, 1) : 0; }
        public void SetJumpHeld(bool value) { jumpHeld = value; }
        public void Face(float x) { if (ControlsEnabled && Alive && Finite(x)) controller.FaceHosted(x); }
        public bool CanDash => ControlsEnabled && Alive && controller != null && controller.CanHostedDash;
        internal float DashCooldownProgress => controller != null ? controller.DashCooldownProgress : 1f;
        internal bool IsDashing => controller != null && controller.IsDashing;
        internal Collider2D BodyCollider => capsule;
        public void Dash()
        {
            if (!CanDash) return;
            controller.Drive(axis, jumpHeld, false, PlayerInput);
            if (!controller.TryHostedDash()) return;
            jumpPressed = false;
            dashEffectActive = true;
            Feedback?.Invoke("dash", capsule.bounds.center);
        }

        public bool Jump()
        {
            if (!ControlsEnabled || !Alive || controller.IsHitReacting || controller.IsDashing) return false;
            jumpPressed = true;
            return true;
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

        private void Update()
        {
            if (!Alive || Time.timeScale == 0) return;
            if (!ControlsEnabled)
            {
                if (cinematic && IsPlayingAuthoredAttack) AdvanceAttack();
                return;
            }
            if (dashEffectActive && !IsDashing)
            {
                dashEffectActive = false;
                Feedback?.Invoke("dash_end", capsule.bounds.center);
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
            dashEffectActive = false;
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
            Health = FighterVitals.MaxHealth; Stamina = GuardRules.MaxStamina; cinematic = false; LastGuardCost = 0f; elapsed = stepTime = 0; wasGrounded = airborne = false;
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
