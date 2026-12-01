using StickFighter;
using UnityEngine;

public sealed partial class StickmanController
{
    private const float PunchStrikeStart = .095f, PunchStrikeEnd = .17f;
    private const float KickStrikeStart = .10f;

    private void LateUpdate() => Animate(Time.deltaTime);

    private void Animate(float dt) => AnimatePose(dt, body.linearVelocity);

    private void AnimateKnockout(float dt)
    {
        knockoutAge += dt;
        float settle = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(knockoutAge / .45f));
        float side = hitDirection * Mathf.Sign(visual.localScale.x);
        float blend = 1f - Mathf.Exp(-28f * dt);
        visual.localRotation = Quaternion.Lerp(visual.localRotation, Quaternion.Euler(0, 0, -hitDirection * 28f * settle), blend);
        visual.localPosition = Vector3.Lerp(visual.localPosition, knockoutVisualRest + Vector3.down * (.14f * settle), blend);
        Pose(waist, -side * 14f, blend); Pose(neck, side * 18f, blend);
        Pose(leftArm, 35f, blend); Pose(rightArm, 48f, blend);
        Pose(leftElbow, 80f, blend); Pose(rightElbow, 95f, blend);
        Pose(leftKnee, -38f, blend); Pose(rightKnee, -32f, blend);
    }

    private void AnimatePose(float dt, Vector2 velocity)
    {
        if (IsKnockedOut) { AnimateKnockout(dt); return; }
        Vector2 hitSlide = (Vector2)transform.position - hitSlidePosition;
        hitSlidePosition = transform.position;
        if (IsHitReacting && feetReady)
        {
            leftFoot += hitSlide;
            rightFoot += hitSlide;
        }
        if (Mathf.Abs(move) > 0.01f)
        {
            float direction = Mathf.Sign(move);
            inputHold = direction == inputDirection ? inputHold + dt : dt;
            inputDirection = direction;
            jumpGuard = false;
        }
        else inputHold = 0f;
        actionTime = Mathf.Max(0f, actionTime - dt);
        if (actionQueued && actionTime <= 0f && !hostedAuthoredAttack) StartSkill(queuedSkill);
        actionTransition += dt;
        float speed = Mathf.Abs(velocity.x);
        float blend = 1f - Mathf.Exp(-24f * dt);
        runBlend = Mathf.MoveTowards(runBlend, grounded && !IsHitReacting ? Mathf.Clamp01(speed / moveSpeed) : 0f, dt * 8f);
        momentum = Mathf.Lerp(momentum, grounded ? accelerationX : 0f, 1f - Mathf.Exp(-12f * dt));
        contactCompression = Mathf.MoveTowards(contactCompression, 0f, dt * 8f);
        turnBlend = Mathf.MoveTowards(turnBlend, 0f, dt * 5f);
        UpdateFacing(dt);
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
        float hitPhase = hitDuration > 0f ? 1f - hitTime / hitDuration : 1f;
        float hitWeight = IsHitReacting && !hostedAuthoredAttack
            ? Pulse(hitPhase, 0f, 0.12f, 0.32f, 1f) * hitStrength : 0f;
        float recoil = hitDirection * facing * hitWeight;
        float footLead = grounded ? Mathf.Clamp((leftFoot.x - rightFoot.x) * facing / 0.65f, -1f, 1f) : 0f;
        float gaitTurn = footLead * runBlend;
        armSwing = Mathf.Lerp(armSwing, gaitTurn * Mathf.Lerp(14f, 28f, runBlend), 1f - Mathf.Exp(-16f * dt));
        elbowSwing = Mathf.Lerp(elbowSwing, armSwing, 1f - Mathf.Exp(-10f * dt));
        float lean = grounded ? -3.5f * runBlend - Mathf.Clamp(momentum * facing * 0.07f, -3f, 3f) : -4f * runBlend;
        if (IsDashing) lean -= 9f * Mathf.Clamp01(dashRemaining / FighterKinematics.DashDuration);
        float t = (1f - actionTime / ActionDuration) * NativePoseDuration;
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
        bool linearPunch = active > 0f && t >= PunchStrikeStart && t <= PunchStrikeEnd;
        float extension = FighterKinematics.StrikeExtension(t, PunchStrikeStart, PunchStrikeEnd, .20f, .36f) * active;
        float settle = Pulse(t, 0.20f, 0.28f, 0.34f, 0.58f) * active;
        float side = leftPunch ? -1f : 1f;
        float hipAngle = -4f * gaitTurn * (1f - combatBlend) + side * (5f * load - 8f * hipDrive);
        hipAngle += Mathf.Clamp((rightFoot.y - leftFoot.y) * facing * 12f, -4f, 4f) * (grounded ? 1f : 0f);
        float chestAngle = lean + 3f * gaitTurn * (1f - combatBlend) + combatBlend * (-6f + 8f * load - 12f * chestDrive + 3f * settle);
        hipAngle = Mathf.Lerp(hipAngle, -2f * prepare - Mathf.Clamp(velocity.x * facing, -3f, 3f) * 0.4f, jumpWeight);
        chestAngle = Mathf.Lerp(chestAngle, jumpLean, jumpWeight);
        chestAngle -= 2f * recoveryGuard * (1f - combatBlend) * (1f - jumpBlend);
        if (Kicking) chestAngle = 8f * Pulse(t, 0.08f, 0.22f, 0.28f, 0.50f);
        hipAngle -= 5f * recoil;
        chestAngle -= 25f * recoil;
        Pose(hips, hipAngle, blend);
        float abdomenAngle = lean + 1.5f * gaitTurn * (1f - combatBlend) + combatBlend * (-6f + 7f * load - 8f * abdomenDrive + 2f * settle);
        abdomenAngle = Mathf.Lerp(abdomenAngle, jumpLean * 0.65f, jumpWeight) - 12f * recoil;
        Pose(waist, abdomenAngle - hipAngle, blend * Mathf.Lerp(1f, 0.45f, turnBlend));
        Pose(chest, chestAngle - abdomenAngle, blend * Mathf.Lerp(1f, 0.35f, turnBlend));
        Pose(neck, -Mathf.DeltaAngle(0f, hips.localEulerAngles.z)
            - Mathf.DeltaAngle(0f, waist.localEulerAngles.z)
            - Mathf.DeltaAngle(0f, chest.localEulerAngles.z) + 2f * settle + 2f * landingFollow + 12f * recoil, blend);
        Pose(visual, 0f, blend);

        float air = grounded ? 0f : 1f;
        float attackingArm = 38f - 18f * load + 62f * shoulderDrive + 5f * settle;
        float attackingElbow = 135f + 10f * load - 127f * extension;
        float guardArm = 48f - 18f * chestDrive;
        float guardElbow = 120f + 18f * chestDrive - 5f * settle;
        float armBlend = 1f - Mathf.Exp(-(actionTime > 0f ? 90f : 24f) * dt);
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
        leftArmTarget = Mathf.Lerp(leftArmTarget, 42f, hitWeight);
        rightArmTarget = Mathf.Lerp(rightArmTarget, 55f, hitWeight);
        leftElbowTarget = Mathf.Lerp(leftElbowTarget, 110f, hitWeight);
        rightElbowTarget = Mathf.Lerp(rightElbowTarget, 125f, hitWeight);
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
            float height = Mathf.Lerp(Mathf.Lerp(Proportions.StandingHeight, Proportions.StandingHeight * .97f, runBlend) + runningLift, Proportions.StandingHeight * .92f, combatBlend)
                - compression * (1f - combatBlend) - 0.09f * load + 0.025f * legDrive - 0.22f * landing - 0.12f * prepare;
            shift = Mathf.Lerp(shift, ((leftFoot.x + rightFoot.x) * 0.5f - 0.10f * facing - transform.position.x) * facing,
                turnPreparation * (1f - combatBlend));
            height = Mathf.Lerp(height, Proportions.StandingHeight + .04f, turnPreparation * (1f - combatBlend));
            height -= 0.06f * hitWeight;
            leftHeelLift *= 1f - turnPreparation;
            rightHeelLift *= 1f - turnPreparation;
            bool rearLeft = (leftFoot.x - rightFoot.x) * visual.localScale.x < 0f;
            SetFoot(leftSole, leftFoot, leftHeelLift * (1f - combatBlend) + (rearLeft ? legDrive * 24f : 0f), leftGroundAngle);
            SetFoot(rightSole, rightFoot, rightHeelLift * (1f - combatBlend) + (rearLeft ? 0f : legDrive * 24f), rightGroundAngle);
            PlaceHips(shift, height, dt);
            // The toe stays planted as the rear heel rises and extends the supporting knee.
            SetFoot(leftSole, leftFoot, leftHeelLift * (1f - combatBlend) + (rearLeft ? legDrive * 24f : 0f), leftGroundAngle);
            SetFoot(rightSole, rightFoot, rightHeelLift * (1f - combatBlend) + (rearLeft ? 0f : legDrive * 24f), rightGroundAngle);
            if (!Kicking || !kickLeft) SolveLimb(leftLeg, leftKnee, leftSole.TransformPoint(Vector3.zero), false);
            if (!Kicking || kickLeft) SolveLimb(rightLeg, rightKnee, rightSole.TransformPoint(Vector3.zero), false);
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
            float handWeight = Mathf.Max(combatBlend, stanceGuard * Mathf.Lerp(1f, 0.7f, runBlend));
            float punchWeight = linearPunch ? 1f : combatBlend;
            Vector3 leftTarget = Vector3.Lerp(leftGuard, strike, leftPunch && activeSkill == CombatSkill.Punch ? punchWeight : 0f);
            Vector3 rightTarget = Vector3.Lerp(rightGuard, strike, !leftPunch && activeSkill == CombatSkill.Punch ? punchWeight : 0f);
            SolveLimb(leftArm, leftElbow, Vector3.Lerp(leftElbow.Find("Tip").position, leftTarget,
                linearPunch && leftPunch ? 1f : handWeight), true);
            SolveLimb(rightArm, rightElbow, Vector3.Lerp(rightElbow.Find("Tip").position, rightTarget,
                linearPunch && !leftPunch ? 1f : handWeight), true);
        }
        if (!linearPunch) BlendActionPose(true);
        if (Kicking) AnimateKick(t, dt);
        if (externalControl && !hostedAuthoredAttack && !HostedGuarding)
            FitFeetToBodyBase(false);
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

    private void UpdateFacing(float dt)
    {
        bool redirect = Mathf.Abs(move) > 0.01f && Mathf.Sign(move) != Mathf.Sign(visual.localScale.x);
        turnPreparation = Mathf.MoveTowards(turnPreparation, redirect ? 1f : 0f, dt * 14f);
        // Facing follows intent; velocity and planted-foot animation must not reject a turn.
        if (hostedAuthoredAttack || IsDashing) return;
        if (!redirect || actionTime > 0f || IsHitReacting) return;
        ChangeFacing(Mathf.Sign(move));
        turnBlend = 1f;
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

    private void AnimateKick(float t, float dt)
    {
        var upper = kickLeft ? leftLeg : rightLeg;
        var lower = kickLeft ? leftKnee : rightKnee;
        var sole = kickLeft ? leftSole : rightSole;
        float open = Mathf.SmoothStep(0f, 1f, t / KickStrikeStart);
        float extension = FighterKinematics.StrikeExtension(t, KickStrikeStart, .22f, .28f, .50f);
        Vector3 chamber = Vector3.Lerp(kickStart, kickChamber, open);
        Vector3 target = transform.TransformPoint(Vector3.Lerp(chamber, kickTarget, extension));
        if (grounded && t > 0.48f)
        {
            float x = transform.position.x + (kickLeft ? -0.26f : 0.26f) * visual.localScale.x;
            SampleContact(x, bodyCollider.bounds.min.y + GroundOffset, out var floor, out _);
            Vector3 ankle = (Vector3)floor + sole.TransformVector(Vector3.zero);
            target = Vector3.Lerp(target, ankle, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, KickPoseDuration, t)));
        }
        SolveLimb(upper, lower, target, false);
        sole.localRotation = Quaternion.Euler(0f, 0f, -12f * extension);
        sole.position = lower.Find("Tip").position - sole.TransformVector(Vector3.zero);
        if (kickLeft) { leftFoot = sole.position; leftContact = false; }
        else { rightFoot = sole.position; rightContact = false; }
    }

    private static void Pose(Transform joint, float angle, float blend)
    {
        joint.localRotation = Quaternion.Slerp(joint.localRotation,
            Quaternion.Euler(0f, 0f, angle), blend);
    }
}
