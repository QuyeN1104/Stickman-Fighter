using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
public sealed class StickmanController : MonoBehaviour
{
    private const float PunchDuration = 0.64f;
    private const float KickDuration = 0.70f;
    private enum CombatSkill { Punch, Kick }
    private const float JumpAnticipation = 0.04f;
    private const float JumpPushDuration = 0.06f;

    [SerializeField] private InputActionAsset controls;
    [SerializeField] private bool externalControl;
    [SerializeField, Min(0.1f)] private float moveSpeed = 6f;
    [SerializeField, Min(0.1f)] private float jumpSpeed = 11f;
    [SerializeField] private Transform visual;
    [SerializeField] private Transform waist, neck;
    [SerializeField] private Transform leftArm, rightArm, leftElbow, rightElbow;
    [SerializeField] private Transform leftLeg, rightLeg, leftKnee, rightKnee;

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
    private Vector3 kickStart;
    private Transform[] actionJoints;
    private Quaternion[] actionFromRotations;
    private Vector3[] actionFromPositions;
    private Vector3 actionFromVisual;
    private bool Kicking => actionTime > 0f && activeSkill == CombatSkill.Kick;
    private float hostedDuration, queuedHostedDuration;
    private Transform[] poseChannels;
    private Quaternion[] restRotations;
    public event System.Action<bool> SkillStarted;
    public float AttackRemaining => actionTime;
    public bool IsGrounded => grounded;
    public float Facing => visual.localScale.x;
    private float ActionDuration => externalControl && hostedDuration > 0f ? hostedDuration
        : activeSkill == CombatSkill.Kick ? KickDuration : PunchDuration;
    private float jumpWindup, takeoffTime, airborneTime, jumpProgress, launchVelocity;
    private float fallSpeed, landingStrength, landingDuration = 0.22f, recoveryGuard, jumpBlend;
    private bool landingPending, jumpGuard;
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<CapsuleCollider2D>();
        inputs = Instantiate(controls);
        moveAction = inputs.FindAction("Player/Move", true);
        jumpAction = inputs.FindAction("Player/Jump", true);
        groundFilter = new ContactFilter2D { useTriggers = false };
        groundFilter.SetNormalAngle(45f, 135f);
        ConfigureUpperBody();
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
        hostedDuration = queuedHostedDuration = 0f;
        actionTime = landingTime = 0f;
        wasGrounded = feetReady = stepping = actionQueued = running = leftContact = rightContact = false;
        inputHold = inputDirection = actionTransition = 0f;
        runningLift = jumpWindup = takeoffTime = airborneTime = fallSpeed = recoveryGuard = jumpBlend = 0f;
        landingPending = jumpGuard = false;
        combatBlend = momentum = armSwing = elbowSwing = contactCompression = turnBlend = turnPreparation = 0f;
        accelerationX = leftHeelLift = rightHeelLift = 0f;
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

    public void Drive(float axis, bool heldJump, bool pressedJump, bool readDevices = false)
    {
        if (!externalControl || !isActiveAndEnabled) return;
        if (readDevices)
        {
            axis += moveAction.ReadValue<Vector2>().x;
            heldJump |= jumpAction.IsPressed();
            pressedJump |= jumpAction.WasPressedThisFrame();
        }
        move = float.IsNaN(axis) || float.IsInfinity(axis) ? 0f : Mathf.Clamp(axis, -1f, 1f);
        jumpHeld = heldJump;
        if (pressedJump) lastJumpPressed = Time.time;
    }

    public bool RequestHostedAttack(bool kick, float duration)
    {
        if (!externalControl || !isActiveAndEnabled || actionTime > .18f
            || float.IsNaN(duration) || float.IsInfinity(duration) || duration < .2f || duration > 2f) return false;
        queuedHostedDuration = duration;
        RequestSkill(kick ? CombatSkill.Kick : CombatSkill.Punch);
        return true;
    }

    public void FaceHosted(float worldX)
    {
        if (externalControl && actionTime <= 0f && Mathf.Abs(worldX - transform.position.x) > .1f)
        {
            float direction = Mathf.Sign(worldX - transform.position.x);
            if (direction != Mathf.Sign(visual.localScale.x)) ChangeFacing(direction);
        }
    }

    public Vector2 StrikePoint(bool kick, bool authored = false)
    {
        if (authored) return kick ? rightSole.position : rightWrist.position;
        if (kick) return (kickLeft ? leftSole : rightSole).position;
        return (leftPunch ? leftWrist : rightWrist).position;
    }

    public void ApplyHostedPose(float[] angles, float weight)
    {
        if (!externalControl || angles == null || angles.Length != poseChannels.Length) return;
        for (int i = 0; i < poseChannels.Length; i++)
            poseChannels[i].localRotation = Quaternion.Slerp(poseChannels[i].localRotation,
                restRotations[i] * Quaternion.Euler(0, 0, angles[i]), Mathf.Clamp01(weight));
        chest.localRotation = Quaternion.Slerp(chest.localRotation, Quaternion.identity, Mathf.Clamp01(weight));
        // Authored feet follow the prototype shins; normal gait continues to own planted feet outside attacks.
        leftSole.position = Vector3.Lerp(leftSole.position, leftKnee.Find("Tip").position, Mathf.Clamp01(weight));
        rightSole.position = Vector3.Lerp(rightSole.position, rightKnee.Find("Tip").position, Mathf.Clamp01(weight));
    }

    public void CancelHostedInput()
    {
        if (!externalControl) return;
        move = 0f; jumpHeld = false;
        lastJumpPressed = float.NegativeInfinity;
        actionTime = hostedDuration = queuedHostedDuration = 0f;
        jumpWindup = 0f;
        actionQueued = false;
    }

    private void OnDestroy()
    {
        Destroy(inputs);
        Destroy(punchCanvas);
        Destroy(punchEventSystem);
        Destroy(skinSegment);
    }

    public void Punch()
    {
        if (isActiveAndEnabled) RequestSkill(CombatSkill.Punch);
    }

    public void Kick()
    {
        if (isActiveAndEnabled) RequestSkill(CombatSkill.Kick);
    }

    private void RequestSkill(CombatSkill skill)
    {
        // Preserve the existing protected attack window and its final 180 ms input buffer.
        if (actionTime > 0f)
        {
            if (actionTime <= 0.18f)
            {
                queuedSkill = skill;
                actionQueued = true;
            }
            return;
        }
        StartSkill(skill);
    }

    private void StartSkill(CombatSkill skill)
    {
        CaptureActionPose();
        activeSkill = skill;
        hostedDuration = queuedHostedDuration;
        actionTime = ActionDuration;
        actionQueued = false;
        actionTransition = 0f;
        jumpWindup = 0f;
        lastJumpPressed = float.NegativeInfinity;
        if (skill == CombatSkill.Kick)
        {
            kickLeft = !leftContact && rightContact || (leftContact == rightContact
                && (leftFoot.x - rightFoot.x) * visual.localScale.x > 0f);
            var sole = kickLeft ? leftSole : rightSole;
            kickStart = transform.InverseTransformPoint(sole.position);
            if (kickLeft) leftContact = false;
            else rightContact = false;
            SkillStarted?.Invoke(true);
            return;
        }
        leftPunch = nextLeftPunch;
        nextLeftPunch = !nextLeftPunch;
        var elbow = leftPunch ? leftElbow : rightElbow;
        punchStart = transform.InverseTransformPoint(neck.position + visual.TransformVector(
            leftPunch ? new Vector3(0.28f, 0.015f, 0f) : new Vector3(0.16f, -0.025f, 0f)));
        float reach = elbow.localPosition.magnitude + elbow.Find("Tip").localPosition.magnitude - 0.002f;
        Vector3 shoulder = (leftPunch ? leftShoulderRest : rightShoulderRest) + Vector3.right * 0.13f;
        Vector3 peak = new Vector3(0.12f, 0.905f, 0f)
            + Quaternion.Euler(0f, 0f, -14f) * chest.localPosition
            + Quaternion.Euler(0f, 0f, -18f) * shoulder
            + Quaternion.Euler(0f, 0f, 10f) * Vector3.right * reach;
        punchTarget = new Vector2(peak.x * visual.localScale.x,
            bodyCollider.bounds.min.y + 0.09f - transform.position.y + peak.y);
        SkillStarted?.Invoke(false);
    }

    private void CaptureActionPose()
    {
        if (actionJoints == null)
        {
            actionJoints = new[] { hips, waist, chest, neck, leftArm, rightArm, leftElbow, rightElbow,
                leftLeg, rightLeg, leftKnee, rightKnee, leftWrist, rightWrist };
            actionFromRotations = new Quaternion[actionJoints.Length];
            actionFromPositions = new Vector3[actionJoints.Length];
        }
        for (int i = 0; i < actionJoints.Length; i++)
        {
            actionFromRotations[i] = actionJoints[i].localRotation;
            actionFromPositions[i] = actionJoints[i].localPosition;
        }
        actionFromVisual = visual.localPosition;
    }

    private void BlendActionPose(bool arms)
    {
        if (actionTime <= 0f || actionJoints == null) return;
        float blend = Mathf.SmoothStep(0f, 1f, actionTransition / (arms ? 0.05f : 0.065f));
        int first = arms ? 4 : 0, last = arms ? 8 : 4;
        for (int i = first; i < last; i++)
            actionJoints[i].localRotation = Quaternion.Slerp(actionFromRotations[i], actionJoints[i].localRotation, blend);
        if (!arms)
        {
            leftArm.localPosition = Vector3.Lerp(actionFromPositions[4], leftArm.localPosition, blend);
            rightArm.localPosition = Vector3.Lerp(actionFromPositions[5], rightArm.localPosition, blend);
        }
    }

    private void Update()
    {
        if (externalControl) return;
        move = moveAction.ReadValue<Vector2>().x;
        jumpHeld = jumpAction.IsPressed();
        if (jumpAction.WasPressedThisFrame())
            lastJumpPressed = Time.time;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.jKey.wasPressedThisFrame) Punch();
            if (Keyboard.current.kKey.wasPressedThisFrame) Kick();
        }
    }

    private void FixedUpdate()
    {
        Vector2 velocity = body.linearVelocity;
        if (velocity.y <= 0.05f) jumping = false;
        grounded = bodyCollider.IsTouching(groundFilter) && !jumping;
        if (!grounded)
            fallSpeed = Mathf.Max(fallSpeed, -velocity.y);
        if (grounded)
        {
            lastGrounded = Time.time;
            if (!wasGrounded && (fallSpeed > 2f || launchVelocity > 0f))
            {
                landingStrength = Mathf.Clamp(Mathf.Pow(fallSpeed / jumpSpeed, 2f)
                    + Mathf.Abs(velocity.x) / moveSpeed * 0.08f, 0f, 1.25f);
                landingDuration = Mathf.Lerp(0.16f, 0.30f, Mathf.Clamp01(landingStrength));
                landingTime = landingDuration;
                landingPending = true;
                jumpGuard = launchVelocity > 0f || airborneTime > 0.12f;
                launchVelocity = 0f;
            }
            fallSpeed = 0f;
        }

        float acceleration = Mathf.Abs(move) > 0.01f ? 45f : 65f;
        float targetSpeed = grounded && Kicking ? 0f : move * moveSpeed;
        float previousSpeed = velocity.x;
        velocity.x = Mathf.MoveTowards(velocity.x, targetSpeed, acceleration * Time.fixedDeltaTime);
        accelerationX = (velocity.x - previousSpeed) / Time.fixedDeltaTime;

        if (jumpWindup > 0f)
        {
            jumpWindup = Mathf.Max(0f, jumpWindup - Time.fixedDeltaTime);
            if (jumpWindup <= 0.00001f || !grounded)
                LaunchJump(ref velocity);
        }
        else if (actionTime <= 0f && Time.time - lastJumpPressed <= 0.12f && Time.time - lastGrounded <= 0.1f)
        {
            lastJumpPressed = float.NegativeInfinity;
            actionTime = 0f;
            actionQueued = jumpGuard = false;
            if (grounded) jumpWindup = JumpAnticipation;
            else LaunchJump(ref velocity);
        }

        if (!jumpHeld && jumping && velocity.y > 0f)
            velocity.y += Physics2D.gravity.y * 2f * Time.fixedDeltaTime;

        wasGrounded = grounded;
        body.linearVelocity = velocity;
    }

    private void LaunchJump(ref Vector2 velocity)
    {
        velocity.y = launchVelocity = jumpSpeed;
        jumping = true;
        jumpWindup = airborneTime = 0f;
        takeoffTime = JumpPushDuration;
        lastGrounded = lastJumpPressed = float.NegativeInfinity;
        grounded = false;
        actionTime = 0f;
        actionQueued = jumpGuard = false;
    }

    private void ConfigureUpperBody()
    {
        var torso = visual.Find("Torso");
        var head = visual.Find("Head");
        if (waist == null)
            waist = visual.Find("Waist");
        if (waist == null)
        {
            waist = new GameObject("Waist").transform;
            waist.SetParent(visual, false);
        }
        if (torso != null)
            torso.SetParent(waist, true);
        else
            torso = waist.Find("Torso");
        leftArm.SetParent(waist, true);
        rightArm.SetParent(waist, true);

        if (neck == null)
            neck = waist.Find("Neck");
        if (neck == null)
        {
            neck = new GameObject("Neck").transform;
            neck.SetParent(waist, false);
            neck.localPosition = new Vector3(0f, 0.85f, 0f);
        }
        if (head != null)
            head.SetParent(neck, true);
        if (neck.Find("Sprite") == null && torso != null)
        {
            var link = Instantiate(torso, neck, false);
            link.name = "Sprite";
            link.localPosition = Vector3.zero;
            link.localRotation = Quaternion.identity;
            var size = link.GetComponent<SpriteRenderer>().sprite.bounds.size;
            link.localScale = new Vector3(0.12f / size.x, 0.2f / size.y, 1f);
        }
        Debug.Assert(leftElbow.parent == leftArm && rightElbow.parent == rightArm
            && leftKnee.parent == leftLeg && rightKnee.parent == rightLeg,
            "Elbows and knees must remain attached to their upper limbs.");
    }

    private void ConfigureSkin()
    {
        var circle = neck.Find("Head").GetComponent<SpriteRenderer>().sprite;
        Debug.Assert(circle != null && circle.bounds.size.x > 0f, "Joint skin needs a valid circle sprite.");
        var texture = Texture2D.whiteTexture;
        skinSegment = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), texture.width);

        foreach (var bone in new[] { leftArm, rightArm, leftElbow, rightElbow, leftLeg, rightLeg, leftKnee, rightKnee })
        {
            var segment = bone.Find("Sprite").GetComponent<SpriteRenderer>();
            float length = -2f * segment.transform.localPosition.y;
            ResizeSkin(segment, 0.18f, length);
            // Rectangular segments and circular caps keep every bend the same width.
            SkinJoint(bone, "Joint", Vector2.zero, 0.18f, circle, segment);
            SkinJoint(bone, "Tip", new Vector2(0f, -length), 0.18f, circle, segment);
        }

        var torso = waist.Find("Torso").GetComponent<SpriteRenderer>();
        ResizeSkin(torso, 0.22f, 0.83f);
        SkinJoint(waist, "Waist Joint", Vector2.zero, 0.22f, circle, torso);
        SkinJoint(waist, "Torso Cap", new Vector2(0f, 0.795f), 0.22f, circle, torso);
        var neckSkin = neck.Find("Sprite").GetComponent<SpriteRenderer>();
        ResizeSkin(neckSkin, 0.18f, 0.2f);
        SkinJoint(neck, "Joint", Vector2.zero, 0.18f, circle, neckSkin);
    }

    private void ResizeSkin(SpriteRenderer renderer, float width, float height)
    {
        renderer.sprite = skinSegment;
        renderer.transform.localScale = new Vector3(width / skinSegment.bounds.size.x,
            height / skinSegment.bounds.size.y, 1f);
    }

    private static void SkinJoint(Transform parent, string name, Vector2 position, float diameter,
        Sprite circle, SpriteRenderer segment)
    {
        var cap = parent.Find(name);
        if (cap == null)
        {
            cap = new GameObject(name, typeof(SpriteRenderer)).transform;
            cap.SetParent(parent, false);
        }
        cap.localPosition = position;
        cap.localRotation = Quaternion.identity;
        cap.localScale = new Vector3(diameter / circle.bounds.size.x, diameter / circle.bounds.size.y, 1f);
        var renderer = cap.GetComponent<SpriteRenderer>();
        renderer.sprite = circle;
        renderer.color = segment.color;
        renderer.sharedMaterial = segment.sharedMaterial;
        renderer.sortingOrder = segment.sortingOrder;
    }

    private void ConfigureChest()
    {
        chest = new GameObject("Chest").transform;
        chest.SetParent(waist, false);
        chest.localPosition = new Vector3(0f, 0.40f, 0f);
        var lowerTorso = waist.Find("Torso").GetComponent<SpriteRenderer>();
        var upperTorso = Instantiate(lowerTorso, chest, false);
        upperTorso.name = "Torso";
        lowerTorso.transform.localPosition = new Vector3(0f, 0.20f, 0f);
        upperTorso.transform.localPosition = new Vector3(0f, 0.195f, 0f);
        ResizeSkin(lowerTorso, 0.22f, 0.43f);
        ResizeSkin(upperTorso, 0.22f, 0.43f);
        waist.Find("Torso Cap").SetParent(chest, true);
        SkinJoint(chest, "Joint", Vector2.zero, 0.22f,
            neck.Find("Head").GetComponent<SpriteRenderer>().sprite, lowerTorso);
        neck.SetParent(chest, true);
        leftArm.SetParent(chest, true);
        rightArm.SetParent(chest, true);
    }

    private Transform CreateFoot(string name, Transform knee)
    {
        var foot = new GameObject(name).transform;
        foot.SetParent(visual, false);
        var segment = Instantiate(knee.Find("Sprite"), foot, false).GetComponent<SpriteRenderer>();
        segment.transform.localPosition = new Vector3(-0.09f, 0f, 0f);
        ResizeSkin(segment, 0.18f, 0.18f);
        var circle = knee.Find("Tip").GetComponent<SpriteRenderer>().sprite;
        SkinJoint(foot, "Toe", Vector2.zero, 0.18f, circle, segment);
        SkinJoint(foot, "Heel", new Vector2(-0.18f, 0f), 0.18f, circle, segment);
        return foot;
    }

    private void ConfigureHands()
    {
        leftHipRest = leftLeg.localPosition;
        rightHipRest = rightLeg.localPosition;
        leftWrist = CreateHand(leftElbow);
        rightWrist = CreateHand(rightElbow);
    }

    private Transform CreateHand(Transform elbow)
    {
        var wrist = elbow.Find("Wrist");
        if (wrist != null) return wrist;
        wrist = new GameObject("Wrist").transform;
        wrist.SetParent(elbow, false);
        wrist.localPosition = elbow.Find("Tip").localPosition;
        var segment = elbow.Find("Tip").GetComponent<SpriteRenderer>();
        SkinJoint(wrist, "Hand", new Vector2(0f, -0.06f), 0.16f, segment.sprite, segment);
        return wrist;
    }

    private void LateUpdate() => Animate(Time.deltaTime);

    private void Animate(float dt) => AnimatePose(dt, body.linearVelocity);

    private void AnimatePose(float dt, Vector2 velocity)
    {
        if (Mathf.Abs(move) > 0.01f)
        {
            float direction = Mathf.Sign(move);
            inputHold = direction == inputDirection ? inputHold + dt : dt;
            inputDirection = direction;
            jumpGuard = false;
        }
        else inputHold = 0f;
        actionTime = Mathf.Max(0f, actionTime - dt);
        if (actionQueued && actionTime <= 0f) StartSkill(queuedSkill);
        actionTransition += dt;
        float speed = Mathf.Abs(velocity.x);
        float blend = 1f - Mathf.Exp(-24f * dt);
        runBlend = Mathf.MoveTowards(runBlend, grounded ? speed / moveSpeed : 0f, dt * 10f);
        momentum = Mathf.Lerp(momentum, grounded ? accelerationX : 0f, 1f - Mathf.Exp(-12f * dt));
        contactCompression = Mathf.MoveTowards(contactCompression, 0f, dt * 8f);
        turnBlend = Mathf.MoveTowards(turnBlend, 0f, dt * 5f);
        bool redirect = Mathf.Abs(move) > 0.01f && Mathf.Sign(move) != Mathf.Sign(visual.localScale.x)
            && velocity.x * move >= 0f;
        turnPreparation = Mathf.MoveTowards(turnPreparation, redirect ? 1f : 0f, dt * 14f);
        float turnKneeLimit = 20f + Mathf.Abs(leftFoot.y - rightFoot.y) * 180f;
        bool turnSupport = (!stepping || stepTime / stepDuration <= 0.15f || stepTime / stepDuration >= 0.85f)
            && Mathf.Abs(Mathf.DeltaAngle(0f, leftKnee.localEulerAngles.z)) < turnKneeLimit
            && Mathf.Abs(Mathf.DeltaAngle(0f, rightKnee.localEulerAngles.z)) < turnKneeLimit;
        if (redirect && actionTime <= 0f && grounded && jumpWindup <= 0f && !landingPending
            && landingTime < landingDuration * 0.5f && turnPreparation >= 0.8f && turnSupport)
        {
            ChangeFacing(Mathf.Sign(move));
            turnBlend = 1f;
        }
        leftLeg.localPosition = Vector3.Lerp(leftLeg.localPosition, leftHipRest, blend);
        rightLeg.localPosition = Vector3.Lerp(rightLeg.localPosition, rightHipRest, blend);
        landingTime = Mathf.Max(0f, landingTime - dt);
        takeoffTime = Mathf.Max(0f, takeoffTime - dt);
        airborneTime = grounded ? 0f : airborneTime + dt;
        float landingPhase = 1f - landingTime / Mathf.Max(0.001f, landingDuration);
        float landing = landingTime > 0f ? Pulse(landingPhase, 0f, 0.20f, 0.30f, 1f) * landingStrength : 0f;
        float landingFollow = landingTime > 0f ? Pulse(landingPhase, 0.08f, 0.35f, 0.45f, 1f) * landingStrength : 0f;
        float prepare = jumpWindup > 0f ? Mathf.SmoothStep(0f, 1f,
            1f - jumpWindup / JumpAnticipation + dt / JumpAnticipation) : 0f;
        float push = !grounded ? Pulse(airborneTime, 0f, 0.05f, 0.07f, 0.17f) : 0f;
        float ascent = Mathf.Clamp01(velocity.y / Mathf.Max(0.1f, launchVelocity > 0f ? launchVelocity : jumpSpeed));
        float descent = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(-velocity.y / (jumpSpeed * 0.7f)));
        jumpProgress = grounded ? 1f : velocity.y >= 0f ? 0.5f * (1f - ascent)
            : 0.5f + 0.5f * Mathf.Clamp01(-velocity.y / jumpSpeed);
        recoveryGuard = Mathf.MoveTowards(recoveryGuard,
            landingTime < landingDuration * 0.45f ? 1f : 0f, dt * 18f);
        jumpBlend = Mathf.MoveTowards(jumpBlend,
            !grounded || jumpWindup > 0f || landingTime > 0f ? 1f : 0f, dt * 35f);

        if (grounded)
        {
            if (landingPending)
            {
                PlantLandingFeet();
                landingPending = false;
            }
            if (jumpWindup > 0f && feetReady)
            {
                stepping = running = false;
                leftHeelLift = rightHeelLift = 0f;
                PrepareJumpFoot(ref leftFoot, ref leftContact, ref leftGroundAngle, dt);
                PrepareJumpFoot(ref rightFoot, ref rightContact, ref rightGroundAngle, dt);
            }
            else if (!(landingTime > landingDuration * 0.55f && speed < 0.15f))
                UpdateFeet(velocity.x, dt);
        }
        else
        {
            stepping = running = false;
            if (takeoffTime > 0f)
            {
                float elapsed = JumpPushDuration - takeoffTime;
                bool onlyLeft = leftContact && !rightContact;
                leftContact &= elapsed < (onlyLeft ? 0.038f : 0.026f);
                rightContact &= elapsed < 0.038f;
            }
            else leftContact = rightContact = false;
            feetReady = false;
            runningLift = Mathf.MoveTowards(runningLift, 0f, dt);
        }

        float facing = visual.localScale.x;
        float footLead = grounded ? Mathf.Clamp((leftFoot.x - rightFoot.x) * facing / 0.65f, -1f, 1f) : 0f;
        float gaitTurn = footLead * runBlend;
        armSwing = Mathf.Lerp(armSwing, gaitTurn * Mathf.Lerp(22f, 52f, runBlend), 1f - Mathf.Exp(-16f * dt));
        elbowSwing = Mathf.Lerp(elbowSwing, armSwing, 1f - Mathf.Exp(-10f * dt));
        float lean = grounded ? -3.5f * runBlend - Mathf.Clamp(momentum * facing * 0.07f, -3f, 3f) : -4f * runBlend;
        float t = ActionDuration - actionTime;
        float active = actionTime > 0f && activeSkill == CombatSkill.Punch ? 1f : 0f;
        combatBlend = Mathf.MoveTowards(combatBlend, actionTime > 0f ? 1f : 0f, dt / 0.05f);
        float stanceGuard = Mathf.Max(combatBlend, recoveryGuard * (1f - jumpBlend));
        float jumpWeight = jumpBlend * (1f - combatBlend);
        float jumpLean = -7f * prepare + 2f * push
            - Mathf.Clamp(velocity.x * facing * 0.65f, -4f, 4f) * (grounded ? landingFollow : 1f)
            - 7f * landing;
        // Skills own attack joints immediately; footwork and jump balance supply the remaining pose.
        float load = Pulse(t, 0f, 0.055f, 0.08f, 0.16f) * active;
        float legDrive = Pulse(t, 0.025f, 0.09f, 0.20f, 0.48f) * active;
        float hipDrive = Pulse(t, 0.04f, 0.11f, 0.21f, 0.50f) * active;
        float abdomenDrive = Pulse(t, 0.05f, 0.12f, 0.22f, 0.51f) * active;
        float chestDrive = Pulse(t, 0.055f, 0.13f, 0.23f, 0.52f) * active;
        float shoulderDrive = Pulse(t, 0.07f, 0.15f, 0.21f, 0.43f) * active;
        float extension = Pulse(t, 0.095f, 0.17f, 0.20f, 0.36f) * active;
        float settle = Pulse(t, 0.20f, 0.28f, 0.34f, 0.58f) * active;
        float side = leftPunch ? -1f : 1f;
        float hipAngle = -4f * gaitTurn * (1f - combatBlend) + side * (5f * load - 8f * hipDrive);
        hipAngle += Mathf.Clamp((rightFoot.y - leftFoot.y) * facing * 12f, -4f, 4f) * (grounded ? 1f : 0f);
        float chestAngle = lean + 3f * gaitTurn * (1f - combatBlend) + combatBlend * (-6f + 8f * load - 12f * chestDrive + 3f * settle);
        hipAngle = Mathf.Lerp(hipAngle, -2f * prepare - Mathf.Clamp(velocity.x * facing, -3f, 3f) * 0.4f, jumpWeight);
        chestAngle = Mathf.Lerp(chestAngle, jumpLean, jumpWeight);
        chestAngle -= 2f * recoveryGuard * (1f - combatBlend) * (1f - jumpBlend);
        if (Kicking) chestAngle = 8f * Pulse(t, 0.08f, 0.22f, 0.28f, 0.50f);
        Pose(hips, hipAngle, blend);
        float abdomenAngle = lean + 1.5f * gaitTurn * (1f - combatBlend) + combatBlend * (-6f + 7f * load - 8f * abdomenDrive + 2f * settle);
        abdomenAngle = Mathf.Lerp(abdomenAngle, jumpLean * 0.65f, jumpWeight);
        Pose(waist, abdomenAngle - hipAngle, blend * Mathf.Lerp(1f, 0.45f, turnBlend));
        Pose(chest, chestAngle - abdomenAngle, blend * Mathf.Lerp(1f, 0.35f, turnBlend));
        Pose(neck, -Mathf.DeltaAngle(0f, hips.localEulerAngles.z)
            - Mathf.DeltaAngle(0f, waist.localEulerAngles.z)
            - Mathf.DeltaAngle(0f, chest.localEulerAngles.z) + 2f * settle + 2f * landingFollow, blend);
        Pose(visual, 0f, blend);

        float air = grounded ? 0f : 1f;
        float attackingArm = 38f - 18f * load + 62f * shoulderDrive + 5f * settle;
        float attackingElbow = 135f + 10f * load - 127f * extension;
        float guardArm = 48f - 18f * chestDrive;
        float guardElbow = 120f + 18f * chestDrive - 5f * settle;
        float armBlend = 1f - Mathf.Exp(-(actionTime > 0f ? 65f : 24f) * dt);
        float jumpArm = prepare > 0f ? -35f * prepare : !grounded ? Mathf.Lerp(55f, 150f, ascent) + 6f * push
            : Mathf.Lerp(48f, 75f, Mathf.Clamp01(landingFollow));
        float jumpElbow = prepare > 0f ? 20f : !grounded ? Mathf.Lerp(95f, 22f, ascent)
            : Mathf.Lerp(120f, 45f, Mathf.Clamp01(landingFollow));
        float leftArmTarget = Mathf.Lerp(Mathf.Lerp(-8f - armSwing - air * 20f - momentum * facing * 0.10f,
            48f - armSwing * 0.25f, recoveryGuard), leftPunch ? attackingArm : guardArm, combatBlend);
        float rightArmTarget = Mathf.Lerp(Mathf.Lerp(8f + armSwing + air * 20f - momentum * facing * 0.08f,
            38f + armSwing * 0.25f, recoveryGuard), leftPunch ? guardArm : attackingArm, combatBlend);
        float leftElbowTarget = Mathf.Lerp(Mathf.Lerp(20f + runBlend * 45f - elbowSwing * 0.20f + air * 15f,
            120f, recoveryGuard), leftPunch ? attackingElbow : guardElbow, combatBlend);
        float rightElbowTarget = Mathf.Lerp(Mathf.Lerp(25f + runBlend * 42f + elbowSwing * 0.20f + air * 15f,
            135f, recoveryGuard), leftPunch ? guardElbow : attackingElbow, combatBlend);
        if (Kicking)
        {
            leftArmTarget = 48f;
            rightArmTarget = 38f;
            leftElbowTarget = 120f;
            rightElbowTarget = 130f;
        }
        Pose(leftArm, Mathf.Lerp(leftArmTarget, jumpArm, jumpWeight), armBlend);
        Pose(rightArm, Mathf.Lerp(rightArmTarget, jumpArm - 3f * push, jumpWeight), armBlend * 0.92f);
        Pose(leftElbow, Mathf.Lerp(leftElbowTarget, jumpElbow, jumpWeight), armBlend * 0.85f);
        Pose(rightElbow, Mathf.Lerp(rightElbowTarget, jumpElbow + 4f * push, jumpWeight), armBlend * 0.78f);
        // Axial rotation is projected into the 2D shoulder line; bone lengths stay fixed.
        float shoulderTurn = -0.055f * gaitTurn * (1f - combatBlend)
            + side * (0.07f * load - 0.13f * chestDrive);
        leftArm.localPosition = Vector3.Lerp(leftArm.localPosition, leftShoulderRest + Vector3.right * shoulderTurn, blend);
        rightArm.localPosition = Vector3.Lerp(rightArm.localPosition, rightShoulderRest + Vector3.left * shoulderTurn, blend);

        BlendActionPose(false);
        if (grounded)
        {
            float support = stepping ? (steppingLeft ? rightFoot.x : leftFoot.x) : (leftFoot.x + rightFoot.x) * 0.5f;
            float transfer = Mathf.Clamp((support - transform.position.x) * facing * 0.14f, -0.08f, 0.08f) * runBlend;
            float shift = -0.10f * (1f - combatBlend) + transfer + Mathf.Clamp(momentum * facing * 0.0015f, -0.05f, 0.05f)
                - 0.07f * load + 0.12f * legDrive + 0.025f * settle;
            if (prepare > 0f)
            {
                float supportX = leftContact && !rightContact ? leftFoot.x : rightContact && !leftContact ? rightFoot.x
                    : (leftFoot.x + rightFoot.x) * 0.5f;
                shift = Mathf.Lerp(shift, (supportX - 0.10f * facing - transform.position.x) * facing, prepare);
            }
            float compression = contactCompression * 0.02f + Mathf.Clamp01(Mathf.Abs(momentum) / 65f) * 0.02f;
            float height = Mathf.Lerp(Mathf.Lerp(0.99f, 0.96f, runBlend) + runningLift, 0.90f, combatBlend)
                - compression * (1f - combatBlend) - 0.09f * load + 0.025f * legDrive - 0.22f * landing - 0.12f * prepare;
            shift = Mathf.Lerp(shift, ((leftFoot.x + rightFoot.x) * 0.5f - 0.10f * facing - transform.position.x) * facing,
                turnPreparation * (1f - combatBlend));
            height = Mathf.Lerp(height, 1.04f, turnPreparation * (1f - combatBlend));
            leftHeelLift *= 1f - turnPreparation;
            rightHeelLift *= 1f - turnPreparation;
            bool rearLeft = (leftFoot.x - rightFoot.x) * visual.localScale.x < 0f;
            SetFoot(leftSole, leftFoot, leftHeelLift * (1f - combatBlend) + (rearLeft ? legDrive * 24f : 0f), leftGroundAngle);
            SetFoot(rightSole, rightFoot, rightHeelLift * (1f - combatBlend) + (rearLeft ? 0f : legDrive * 24f), rightGroundAngle);
            PlaceHips(shift, height, dt);
            // The toe stays planted as the rear heel rises and extends the supporting knee.
            SetFoot(leftSole, leftFoot, leftHeelLift * (1f - combatBlend) + (rearLeft ? legDrive * 24f : 0f), leftGroundAngle);
            SetFoot(rightSole, rightFoot, rightHeelLift * (1f - combatBlend) + (rearLeft ? 0f : legDrive * 24f), rightGroundAngle);
            if (!Kicking || !kickLeft) SolveLimb(leftLeg, leftKnee, leftSole.TransformPoint(new Vector3(-0.10f, 0.035f, 0f)), false);
            if (!Kicking || kickLeft) SolveLimb(rightLeg, rightKnee, rightSole.TransformPoint(new Vector3(-0.10f, 0.035f, 0f)), false);
        }
        else
            AnimateJumpLegs(velocity, ascent, descent, dt);

        Pose(leftWrist, (elbowSwing * 0.16f - momentum * facing * 0.08f) * (1f - combatBlend), 1f - Mathf.Exp(-10f * dt));
        Pose(rightWrist, (-elbowSwing * 0.16f - momentum * facing * 0.08f) * (1f - combatBlend), 1f - Mathf.Exp(-10f * dt));
        if (stanceGuard > 0f && jumpWindup <= 0f)
        {
            Vector3 leftGuard = neck.position + visual.TransformVector(new Vector3(0.28f - 0.06f * chestDrive, 0.015f, 0f));
            Vector3 rightGuard = neck.position + visual.TransformVector(new Vector3(0.16f - 0.04f * chestDrive, -0.025f, 0f));
            Vector3 strike = transform.TransformPoint(Vector2.Lerp(punchStart, punchTarget, extension));
            strike += visual.TransformVector(new Vector3(-0.025f * load * (1f - extension), 0f, 0f));
            float handWeight = Mathf.Max(combatBlend, stanceGuard * Mathf.Lerp(1f, 0.7f, runBlend));
            Vector3 leftTarget = Vector3.Lerp(leftGuard, strike, leftPunch && activeSkill == CombatSkill.Punch ? combatBlend : 0f);
            Vector3 rightTarget = Vector3.Lerp(rightGuard, strike, !leftPunch && activeSkill == CombatSkill.Punch ? combatBlend : 0f);
            SolveLimb(leftArm, leftElbow, Vector3.Lerp(leftElbow.Find("Tip").position, leftTarget, handWeight), true);
            SolveLimb(rightArm, rightElbow, Vector3.Lerp(rightElbow.Find("Tip").position, rightTarget, handWeight), true);
        }
        BlendActionPose(true);
        if (Kicking) AnimateKick(t, dt);
    }

    private void PrepareJumpFoot(ref Vector2 foot, ref bool contact, ref float angle, float dt)
    {
        if (contact) return;
        if (SampleContact(foot.x, foot.y, out var target, out angle))
        {
            foot = Vector2.Lerp(foot, target, 1f - Mathf.Exp(-55f * dt));
            contact = Vector2.Distance(foot, target) < 0.01f;
        }
    }

    private void PlantLandingFeet()
    {
        float floor = bodyCollider.bounds.min.y + 0.09f;
        leftContact = SampleContact(leftSole.position.x, floor, out leftFoot, out leftGroundAngle);
        rightContact = SampleContact(rightSole.position.x, floor, out rightFoot, out rightGroundAngle);
        feetReady = true;
        stepping = running = false;
    }

    private void AnimateJumpLegs(Vector2 velocity, float ascent, float descent, float dt)
    {
        float blend = 1f - Mathf.Exp(-Mathf.Lerp(10f, 26f, Mathf.Clamp01(Mathf.Abs(velocity.y) / (jumpSpeed * 0.4f))) * dt);
        if (leftContact || rightContact)
        {
            SetFoot(leftSole, leftFoot, 20f * (1f - takeoffTime / JumpPushDuration), leftGroundAngle);
            SetFoot(rightSole, rightFoot, 22f * (1f - takeoffTime / JumpPushDuration), rightGroundAngle);
            PlaceHips(-0.10f, 1.02f, dt);
            SetFoot(leftSole, leftFoot, 20f * (1f - takeoffTime / JumpPushDuration), leftGroundAngle);
            SetFoot(rightSole, rightFoot, 22f * (1f - takeoffTime / JumpPushDuration), rightGroundAngle);
            if (!Kicking || !kickLeft) SolveLimb(leftLeg, leftKnee, leftSole.TransformPoint(new Vector3(-0.10f, 0.035f, 0f)), false);
            if (!Kicking || kickLeft) SolveLimb(rightLeg, rightKnee, rightSole.TransformPoint(new Vector3(-0.10f, 0.035f, 0f)), false);
            return;
        }
        visual.localPosition = Vector3.Lerp(visual.localPosition, new Vector3(0f, -0.025f, 0f), blend);
        float fold = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.025f, 0.16f, airborneTime))
            * Mathf.Lerp(0.7f, 1f, Mathf.Sin(Mathf.Clamp01(jumpProgress) * Mathf.PI)) * (1f - 0.9f * descent);
        float horizontal = Mathf.Clamp(velocity.x / moveSpeed, -1f, 1f) * visual.localScale.x;
        float trail = -horizontal * 0.14f * (1f - descent) + horizontal * 0.24f * descent;
        float asymmetry = Mathf.Abs(horizontal) * 0.10f * fold;
        Vector3 leftTarget = leftLeg.position + visual.TransformVector(new Vector3(-0.14f + trail, -0.99f + 0.21f * fold + asymmetry, 0f));
        Vector3 rightTarget = rightLeg.position + visual.TransformVector(new Vector3(0.14f + trail, -0.99f + 0.21f * fold - asymmetry * 0.3f, 0f));
        if (!Kicking || !kickLeft) SolveLimb(leftLeg, leftKnee, Vector3.Lerp(leftKnee.Find("Tip").position, leftTarget, blend), false);
        if (!Kicking || kickLeft) SolveLimb(rightLeg, rightKnee, Vector3.Lerp(rightKnee.Find("Tip").position, rightTarget, blend * 0.88f), false);
        float pitch = 18f * ascent * Mathf.SmoothStep(0f, 1f, airborneTime / 0.12f);
        SetFoot(leftSole, Vector2.zero, pitch);
        SetFoot(rightSole, Vector2.zero, pitch * 0.85f);
        leftSole.position = leftKnee.Find("Tip").position - leftSole.TransformVector(new Vector3(-0.10f, 0.035f, 0f));
        rightSole.position = rightKnee.Find("Tip").position - rightSole.TransformVector(new Vector3(-0.10f, 0.035f, 0f));
        leftFoot = leftSole.position;
        rightFoot = rightSole.position;
    }

    private static void SetFoot(Transform foot, Vector2 contact, float heelLift, float groundAngle = 0f)
    {
        foot.position = contact;
        foot.localRotation = Quaternion.Euler(0f, 0f, groundAngle * foot.parent.localScale.x - heelLift);
    }

    private static float Pulse(float t, float start, float peak, float hold, float end)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, peak, t))
            * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hold, end, t)));
    }

    private void ChangeFacing(float facing)
    {
        // Preserve world poses at the mirror change; the following step redirects the joints.
        visual.localScale = new Vector3(facing, 1f, 1f);
        foreach (var joint in new[] { hips, waist, chest, neck, leftArm, rightArm, leftElbow, rightElbow,
            leftLeg, rightLeg, leftKnee, rightKnee, leftWrist, rightWrist })
            joint.localRotation = Quaternion.Euler(0f, 0f, -Mathf.DeltaAngle(0f, joint.localEulerAngles.z));
        foreach (var joint in new[] { leftLeg, rightLeg, leftArm, rightArm })
        {
            var position = joint.localPosition;
            position.x = -position.x;
            joint.localPosition = position;
        }
        armSwing = -armSwing;
        elbowSwing = -elbowSwing;
    }

    private bool SampleContact(float x, float fallback, out Vector2 contact, out float angle)
    {
        // shortcut: contacts attach to static terrain; track platform transforms before supporting moving platforms.
        float originY = Mathf.Max(bodyCollider.bounds.min.y + 0.65f, visual.position.y + 0.25f);
        int count = gameObject.scene.GetPhysicsScene2D().Raycast(new Vector2(x, originY), Vector2.down, 2.5f, groundFilter, groundHits);
        for (int i = 0; i < count; i++)
        {
            var hit = groundHits[i];
            if (hit.collider == bodyCollider || hit.rigidbody != null || hit.fraction <= 0f || hit.normal.y < 0.65f)
                continue;
            contact = hit.point + hit.normal * 0.09f;
            angle = Mathf.Atan2(hit.normal.y, hit.normal.x) * Mathf.Rad2Deg - 90f;
            return true;
        }
        contact = new Vector2(x, fallback);
        angle = 0f;
        return false;
    }

    private void UpdateFeet(float velocity, float dt)
    {
        float floor = bodyCollider.bounds.min.y + 0.09f;
        float facing = visual.localScale.x;
        float speed = Mathf.Abs(velocity), pace = Mathf.Clamp01(speed / moveSpeed);
        bool moving = speed > 0.10f;
        float sustain = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.65f, inputHold));
        running = moving && sustain > 0.65f && speed > 4f;
        leftHeelLift = rightHeelLift = 0f;
        if (!feetReady)
        {
            leftContact = SampleContact(transform.position.x - 0.26f * facing, floor, out leftFoot, out leftGroundAngle);
            rightContact = SampleContact(transform.position.x + 0.26f * facing, floor, out rightFoot, out rightGroundAngle);
            feetReady = true;
            stepping = false;
        }
        if (Kicking)
        {
            stepping = running = false;
            if (kickLeft)
            {
                leftContact = false;
                AdjustKickSupport(ref rightFoot, ref rightContact, ref rightGroundAngle, velocity, dt);
            }
            else
            {
                rightContact = false;
                AdjustKickSupport(ref leftFoot, ref leftContact, ref leftGroundAngle, velocity, dt);
            }
            return;
        }
        float direction = moving ? Mathf.Sign(velocity) : facing;
        if (stepping)
        {
            float phaseBefore = stepTime / stepDuration;
            if (phaseBefore < 0.75f)
            {
                stepDuration = Mathf.Min(stepDuration, stepTime + Mathf.Lerp(0.12f, 0.065f, pace));
                float remaining = Mathf.Max(0f, stepDuration - stepTime - dt);
                float stop = velocity * speed / (2f * 65f);
                float landingX = Mathf.Abs(move) > 0.01f
                    ? transform.position.x + velocity * remaining + direction * Mathf.Lerp(0.14f, 0.30f, pace)
                    : transform.position.x + stop + (steppingLeft ? -0.26f : 0.26f) * facing;
                if (SampleContact(landingX, stepTo.y, out var target, out var angle))
                {
                    stepTo = Vector2.Lerp(stepTo, target, 1f - Mathf.Exp(-40f * dt));
                    stepGroundAngle = angle;
                }
            }
            stepTime = Mathf.Min(stepDuration, stepTime + dt);
            float phase = stepTime / stepDuration;
            float travel = Mathf.SmoothStep(0f, 1f, phase);
            Vector2 foot = Vector2.Lerp(stepFrom, stepTo, travel);
            float arc = 16f * phase * phase * (1f - phase) * (1f - phase);
            foot.y += arc * stepClearance;
            if (steppingLeft)
            {
                leftFoot = foot;
                leftContact = phase >= 1f;
                leftGroundAngle = Mathf.LerpAngle(leftGroundAngle, stepGroundAngle, travel);
            }
            else
            {
                rightFoot = foot;
                rightContact = phase >= 1f;
                rightGroundAngle = Mathf.LerpAngle(rightGroundAngle, stepGroundAngle, travel);
            }
            // A fast advance may release the rear foot briefly when its reach is exhausted.
            float supportX = steppingLeft ? rightFoot.x : leftFoot.x;
            bool flight = speed > 4f && phase > 0.25f
                && (transform.position.x - supportX) * direction > (actionTime > 0f ? 0.55f : 0.42f);
            if (flight)
            {
                if (steppingLeft) rightContact = false;
                else leftContact = false;
            }
            if (!leftContact && !steppingLeft)
                leftFoot = Vector2.Lerp(leftFoot, new Vector2(transform.position.x - direction * 0.38f, floor + 0.055f), 1f - Mathf.Exp(-24f * dt));
            if (!rightContact && steppingLeft)
                rightFoot = Vector2.Lerp(rightFoot, new Vector2(transform.position.x - direction * 0.38f, floor + 0.055f), 1f - Mathf.Exp(-24f * dt));
            if (phase >= 1f)
            {
                stepping = false;
                nextStepLeft = !steppingLeft;
                contactCompression = 1f;
            }
        }
        runningLift = Mathf.Lerp(runningLift, !leftContact && !rightContact && running ? 0.03f : 0f, 1f - Mathf.Exp(-24f * dt));
        if (stepping) return;
        float correction = moving ? velocity * Mathf.Lerp(0.025f, 0.04f, sustain) : 0f;
        float lead = moving ? direction * Mathf.Lerp(0.16f, 0.28f, sustain) + correction : 0f;
        Vector2 leftTarget, rightTarget;
        float leftAngle, rightAngle;
        bool leftGround = SampleContact(transform.position.x + (moving ? lead : -0.26f * facing), floor, out leftTarget, out leftAngle);
        bool rightGround = SampleContact(transform.position.x + (moving ? lead : 0.26f * facing), floor, out rightTarget, out rightAngle);
        float threshold = moving ? Mathf.Lerp(0.05f, 0.14f, sustain) : 0.10f;
        bool leftNeeds = leftGround && (Mathf.Abs(leftTarget.x - leftFoot.x) > threshold || !leftContact);
        bool rightNeeds = rightGround && (Mathf.Abs(rightTarget.x - rightFoot.x) > threshold || !rightContact);
        if (!leftNeeds && !rightNeeds) return;
        bool leadingLeft = (leftFoot.x - rightFoot.x) * direction > 0f;
        steppingLeft = leftNeeds && (!rightNeeds || (!leftContact ? true : !rightContact ? false
            : inputHold > 0f && inputHold < 0.16f ? leadingLeft : nextStepLeft));
        stepFrom = steppingLeft ? leftFoot : rightFoot;
        stepTo = steppingLeft ? leftTarget : rightTarget;
        stepGroundAngle = steppingLeft ? leftAngle : rightAngle;
        stepTime = 0f;
        stepDuration = actionTime > 0f ? 0.10f : Mathf.Lerp(0.18f, 0.12f, pace) + 0.025f * sustain;
        stepClearance = Mathf.Lerp(0.025f, 0.09f, sustain) * Mathf.Lerp(0.6f, 1f, pace);
        if (actionTime > 0f) stepClearance *= 0.7f;
        if (steppingLeft) leftContact = false;
        else rightContact = false;
        stepping = true;
    }

    private void AdjustKickSupport(ref Vector2 foot, ref bool contact, ref float angle, float velocity, float dt)
    {
        if (contact && Mathf.Abs(transform.position.x - foot.x) < 0.62f) return;
        contact = false;
        float x = transform.position.x + velocity * 0.035f;
        if (SampleContact(x, foot.y, out var target, out angle))
        {
            foot = Vector2.Lerp(foot, target, 1f - Mathf.Exp(-45f * dt));
            contact = Vector2.Distance(foot, target) < 0.015f;
        }
    }

    private void AnimateKick(float t, float dt)
    {
        var upper = kickLeft ? leftLeg : rightLeg;
        var lower = kickLeft ? leftKnee : rightKnee;
        var sole = kickLeft ? leftSole : rightSole;
        float open = Mathf.SmoothStep(0f, 1f, t / 0.10f);
        float extension = Pulse(t, 0.08f, 0.22f, 0.28f, 0.50f);
        Vector3 chamber = upper.position + visual.TransformVector(new Vector3(0.25f, -0.48f, 0f));
        Vector3 strike = upper.position + visual.TransformVector(new Vector3(0.98f, -0.10f, 0f));
        Vector3 start = transform.TransformPoint(kickStart) + sole.TransformVector(new Vector3(-0.10f, 0.035f, 0f));
        Vector3 target = Vector3.Lerp(start, chamber, open);
        target = Vector3.Lerp(target, strike, extension);
        if (grounded && t > 0.48f)
        {
            float x = transform.position.x + (kickLeft ? -0.26f : 0.26f) * visual.localScale.x;
            SampleContact(x, bodyCollider.bounds.min.y + 0.09f, out var floor, out _);
            Vector3 ankle = (Vector3)floor + sole.TransformVector(new Vector3(-0.10f, 0.035f, 0f));
            target = Vector3.Lerp(target, ankle, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, KickDuration, t)));
        }
        SolveLimb(upper, lower, target, false);
        sole.localRotation = Quaternion.Euler(0f, 0f, -12f * extension);
        sole.position = lower.Find("Tip").position - sole.TransformVector(new Vector3(-0.10f, 0.035f, 0f));
        if (kickLeft) { leftFoot = sole.position; leftContact = false; }
        else { rightFoot = sole.position; rightContact = false; }
    }

    private void PlaceHips(float shift, float height, float dt)
    {
        float facing = visual.localScale.x;
        float min = Mathf.Min(leftFoot.x, rightFoot.x);
        float max = Mathf.Max(leftFoot.x, rightFoot.x);
        float lean = -Mathf.Sin((hips.localEulerAngles.z + waist.localEulerAngles.z
            + chest.localEulerAngles.z) * Mathf.Deg2Rad) * 0.32f * facing;
        float x = transform.position.x + shift * facing;
        if (!stepping && max - min > 0.16f)
            x = Mathf.Clamp(x, min + 0.08f - lean, max - 0.08f - lean);
        Vector3 leftAnkle = leftSole.TransformPoint(new Vector3(-0.10f, 0.035f, 0f));
        Vector3 rightAnkle = rightSole.TransformPoint(new Vector3(-0.10f, 0.035f, 0f));
        float floor = running ? bodyCollider.bounds.min.y + 0.09f : Mathf.Min(leftFoot.y, rightFoot.y);
        float leftReach = leftKnee.localPosition.magnitude + leftKnee.Find("Tip").localPosition.magnitude - 0.005f;
        float rightReach = rightKnee.localPosition.magnitude + rightKnee.Find("Tip").localPosition.magnitude - 0.005f;
        float leftOffset = leftLeg.position.x - visual.position.x;
        float rightOffset = rightLeg.position.x - visual.position.x;
        float leftSpan = Mathf.Sqrt(leftReach * leftReach - 0.35f * 0.35f);
        float rightSpan = Mathf.Sqrt(rightReach * rightReach - 0.35f * 0.35f);
        bool freeLeft = Kicking && kickLeft, freeRight = Kicking && !kickLeft;
        float lowerX = freeLeft ? rightAnkle.x - rightSpan - rightOffset : freeRight ? leftAnkle.x - leftSpan - leftOffset
            : Mathf.Max(leftAnkle.x - leftSpan - leftOffset, rightAnkle.x - rightSpan - rightOffset);
        float upperX = freeLeft ? rightAnkle.x + rightSpan - rightOffset : freeRight ? leftAnkle.x + leftSpan - leftOffset
            : Mathf.Min(leftAnkle.x + leftSpan - leftOffset, rightAnkle.x + rightSpan - rightOffset);
        x = Mathf.Clamp(x, lowerX, upperX);
        visual.position = new Vector3(x, Mathf.Lerp(visual.position.y, floor + height,
            1f - Mathf.Exp(-22f * dt)), visual.position.z);
        if (actionTime > 0f && actionJoints != null)
        {
            visual.localPosition = Vector3.Lerp(actionFromVisual, visual.localPosition,
                Mathf.SmoothStep(0f, 1f, actionTransition / 0.065f));
            var corrected = visual.position;
            corrected.x = Mathf.Clamp(corrected.x, lowerX, upperX);
            visual.position = corrected;
        }
        // Resolve pelvis reach before solving either leg.
        float leftX = leftAnkle.x - leftLeg.position.x;
        float rightX = rightAnkle.x - rightLeg.position.x;
        float leftY = leftAnkle.y + Mathf.Sqrt(Mathf.Max(0.01f, leftReach * leftReach - leftX * leftX))
            - (leftLeg.position.y - visual.position.y);
        float rightY = rightAnkle.y + Mathf.Sqrt(Mathf.Max(0.01f, rightReach * rightReach - rightX * rightX))
            - (rightLeg.position.y - visual.position.y);
        var position = visual.position;
        position.y = Mathf.Min(position.y, freeLeft ? float.PositiveInfinity : leftY, freeRight ? float.PositiveInfinity : rightY);
        visual.position = position;
    }

    private static void SolveLimb(Transform upper, Transform lower, Vector2 endpoint, bool arm)
    {
        Vector2 target = upper.parent.InverseTransformPoint(endpoint) - upper.localPosition;
        float a = lower.localPosition.magnitude;
        float b = lower.Find("Tip").localPosition.magnitude;
        float distance = Mathf.Clamp(target.magnitude, Mathf.Sqrt(a * a + b * b
            + 2f * a * b * Mathf.Cos((arm ? 150f : 145f) * Mathf.Deg2Rad)), a + b - (arm ? 0.002f : 0.0001f));
        float bend = Mathf.Acos(Mathf.Clamp((distance * distance - a * a - b * b) / (2f * a * b), -1f, 1f));
        float sign = arm ? 1f : -1f;
        float angle = Mathf.Atan2(target.x, -target.y)
            - sign * Mathf.Atan2(b * Mathf.Sin(bend), a + b * Mathf.Cos(bend));
        upper.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
        lower.localRotation = Quaternion.Euler(0f, 0f, sign * bend * Mathf.Rad2Deg);
    }

    private void CreateCombatButtons()
    {
        punchCanvas = new GameObject("Punch Canvas", typeof(Canvas),
            typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        punchCanvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = punchCanvas.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        if (EventSystem.current == null)
        {
            punchEventSystem = new GameObject("Punch Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            punchEventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        CreateActionButton("Punch", "PUNCH [J]", -28f, Punch);
        CreateActionButton("Kick", "KICK [K]", -204f, Kick);
    }

    private void CreateActionButton(string name, string text, float x, UnityEngine.Events.UnityAction action)
    {
        var buttonObject = new GameObject(name + " Button", typeof(RectTransform),
            typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
        buttonObject.transform.SetParent(punchCanvas.transform, false);
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(x, 28f);
        rect.sizeDelta = new Vector2(160f, 64f);
        var image = buttonObject.GetComponent<UnityEngine.UI.Image>();
        image.color = new Color(0.10f, 0.12f, 0.15f);
        var button = buttonObject.GetComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
        button.onClick.AddListener(action);

        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        labelObject.transform.SetParent(rect, false);
        var labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        var label = labelObject.GetComponent<TMPro.TextMeshProUGUI>();
        label.font = TMPro.TMP_Settings.defaultFontAsset;
        label.text = text;
        label.fontSize = 26f;
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
    }

    private static void Pose(Transform joint, float angle, float blend)
    {
        joint.localRotation = Quaternion.Slerp(joint.localRotation,
            Quaternion.Euler(0f, 0f, angle), blend);
    }
}
