using UnityEngine;
using StickFighter;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
public sealed partial class StickmanController : MonoBehaviour
{
    private const float PunchPoseDuration = 0.64f;
    private const float KickPoseDuration = 0.70f;
    private enum CombatSkill { Punch, Kick }
    private const float JumpAnticipation = 0.02f;
    private const float JumpPushDuration = 0.06f;

    [SerializeField] private InputActionAsset controls;
    [SerializeField] private bool externalControl;
    [SerializeField, Min(0.1f)] private float moveSpeed = 2.6f;
    [SerializeField, Min(0.1f)] private float moveAcceleration = 10f;
    [SerializeField, Min(0.1f)] private float moveDeceleration = 14f;
    [SerializeField, Min(0.1f)] private float jumpSpeed = 11f;
    [SerializeField] private Transform visual;
    [SerializeField] private Transform waist, neck;
    [SerializeField] private Transform leftArm, rightArm, leftElbow, rightElbow;
    [SerializeField] private Transform leftLeg, rightLeg, leftKnee, rightKnee;

    [Header("Body Proportions")]
    [Tooltip("Shared by the fighter and move editor. Applied when the fighter is spawned.")]
    [SerializeField] private FighterProportions bodyProportions = new FighterProportions();
    private FighterProportions appliedProportions;
    public FighterProportions Proportions => appliedProportions ?? (bodyProportions ?? (bodyProportions = new FighterProportions()));
    public bool HostedGuarding { get; set; }
    private Transform[] hurtStart, hurtEnd;
    public bool HasHurtRig => hurtStart != null;
    private float GroundOffset => Proportions.Width * .5f;

    private Rigidbody2D body;
    private CapsuleCollider2D bodyCollider;
    private InputActionAsset inputs;
    private InputAction moveAction, jumpAction;
    private ContactFilter2D groundFilter;
    private float move, runBlend;
    private float lastGrounded = float.NegativeInfinity;
    private float lastJumpPressed = float.NegativeInfinity;
    private bool jumpHeld, grounded, jumping;
    private float actionTime, landingTime;
    private bool wasGrounded;
    private GameObject punchCanvas, punchEventSystem;
    private Sprite skinSegment;
    private Transform hips, chest, leftSole, rightSole;
    private Vector3 leftShoulderRest, rightShoulderRest;
    private Vector2 leftFoot, rightFoot, stepFrom, stepTo;
    private float stepTime, stepDuration;
    private bool feetReady, stepping, steppingLeft, nextStepLeft = true;
    private bool actionQueued, leftPunch, nextLeftPunch;
    private float combatBlend;
    private Vector2 punchStart, punchTarget;
    private float accelerationX, momentum, armSwing, elbowSwing;
    private float leftHeelLift, rightHeelLift, leftGroundAngle, rightGroundAngle, stepGroundAngle;
    private float stepClearance, contactCompression, turnBlend, turnPreparation;
    private Vector3 leftHipRest, rightHipRest;
    private Transform leftWrist, rightWrist;
    private bool running, leftContact, rightContact;
    private float runningLift, inputHold, inputDirection;
    private CombatSkill activeSkill, queuedSkill;
    private float actionTransition;
    private bool kickLeft;
    private Vector3 kickStart, kickChamber, kickTarget;
    private Transform[] actionJoints;
    private Quaternion[] actionFromRotations;
    private Vector3[] actionFromPositions;
    private Vector3 actionFromVisual;
    private bool Kicking => actionTime > 0f && activeSkill == CombatSkill.Kick;
    private float hostedDuration, queuedHostedDuration;
    private bool hostedAuthoredAttack;
    private float attackCarrySpeed, attackCarryRemaining;
    private Transform[] poseChannels;
    private Quaternion[] restRotations;
    public event System.Action<bool> SkillStarted;
    public float AttackRemaining => actionTime;
    public bool IsGrounded => grounded;
    public float Facing => visual.localScale.x;
    private float NativePoseDuration => activeSkill == CombatSkill.Kick ? KickPoseDuration : PunchPoseDuration;
    private float ActionDuration => externalControl && hostedDuration > 0f ? hostedDuration : MoveValidator.MaxDuration;
    private float jumpWindup, takeoffTime, airborneTime, jumpProgress, launchVelocity;
    private float fallSpeed, landingStrength, landingDuration = 0.22f, recoveryGuard, jumpBlend;
    private bool landingPending, jumpGuard;
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
    private readonly RaycastHit2D[] strikeHits = new RaycastHit2D[16];
    private float hitTime, hitDuration, hitStrength, hitDirection;
    private Vector2 hitSlidePosition;
    public bool IsHitReacting => hitTime > 0f;
    public bool IsKnockedOut { get; private set; }
    [Header("Impact Feel")]
    [SerializeField, Range(1f, 6f)] private float maximumKnockoutSpeed = 4.8f;
    [SerializeField, Range(0f, 1f)] private float maximumKnockoutLift = .55f;
    [SerializeField, Range(2f, 18f)] private float knockoutGroundBraking = 8f;
    private float knockoutAge;
    private Vector3 knockoutVisualRest;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<CapsuleCollider2D>();
        inputs = Instantiate(controls);
        moveAction = inputs.FindAction("Player/Move", true);
        jumpAction = inputs.FindAction("Player/Jump", true);
        groundFilter = new ContactFilter2D { useTriggers = false };
        groundFilter.SetNormalAngle(45f, 135f);
        OnValidate();
        appliedProportions = bodyProportions.Copy();
        ConfigureUpperBody();
        ApplyBodyProportions();
        ConfigureSkin();
        hips = new GameObject("Hips").transform;
        hips.SetParent(visual, false);
        waist.SetParent(hips, true);
        leftLeg.SetParent(hips, true);
        rightLeg.SetParent(hips, true);
        ConfigureChest();
        leftSole = CreateFoot("Left Foot", leftKnee);
        rightSole = CreateFoot("Right Foot", rightKnee);
        leftShoulderRest = leftArm.localPosition;
        rightShoulderRest = rightArm.localPosition;
        ConfigureHands();
        hurtStart = new[] { neck.Find("Head"), waist, chest, leftArm, leftElbow, rightArm, rightElbow, leftLeg, leftKnee, rightLeg, rightKnee };
        hurtEnd = new[] { neck.Find("Head"), chest, neck, leftElbow, leftWrist, rightElbow, rightWrist, leftKnee, leftKnee.Find("Tip"), rightKnee, rightKnee.Find("Tip") };
        poseChannels = new[] { waist, neck, leftArm, leftElbow, rightArm, rightElbow,
            leftLeg, leftKnee, leftSole, rightLeg, rightKnee, rightSole };
        restRotations = new Quaternion[poseChannels.Length];
        for (int i = 0; i < poseChannels.Length; i++) restRotations[i] = poseChannels[i].localRotation;
    }

    private void OnEnable()
    {
        if (hips != null && (leftWrist == null || rightWrist == null))
            ConfigureHands();
        moveAction.Enable();
        jumpAction.Enable();
        if (punchCanvas != null)
            punchCanvas.SetActive(true);
    }

    private void OnDisable()
    {
        if (inputs != null) inputs.Disable();
        IsKnockedOut = false; knockoutAge = 0f;
        hostedDuration = queuedHostedDuration = 0f;
        hostedAuthoredAttack = false;
        attackCarryRemaining = 0f;
        actionTime = landingTime = 0f;
        dashRemaining = dashCooldown = 0f;
        dashPhysicsStep = false;
        wasGrounded = feetReady = stepping = actionQueued = running = leftContact = rightContact = false;
        inputHold = inputDirection = actionTransition = 0f;
        runningLift = jumpWindup = takeoffTime = airborneTime = fallSpeed = recoveryGuard = jumpBlend = 0f;
        landingPending = jumpGuard = false;
        combatBlend = momentum = armSwing = elbowSwing = contactCompression = turnBlend = turnPreparation = 0f;
        accelerationX = leftHeelLift = rightHeelLift = 0f;
        hitTime = hitDuration = hitStrength = 0f;
        HostedGuarding = false;
        if (punchCanvas != null)
            punchCanvas.SetActive(false);
        move = 0f;
        jumpHeld = jumping = false;
        lastGrounded = lastJumpPressed = float.NegativeInfinity;
    }

    private void Start()
    {
        if (!externalControl) CreateCombatButtons();
    }

    private void OnDestroy()
    {
        Destroy(inputs);
        Destroy(punchCanvas);
        Destroy(punchEventSystem);
        Destroy(skinSegment);
    }

}
