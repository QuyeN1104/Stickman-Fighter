using StickFighter;
using UnityEngine;

public sealed partial class StickmanController
{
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
        float floor = bodyCollider.bounds.min.y + GroundOffset;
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
            PlaceHips(-0.10f, Proportions.StandingHeight + .03f, dt);
            SetFoot(leftSole, leftFoot, 20f * (1f - takeoffTime / JumpPushDuration), leftGroundAngle);
            SetFoot(rightSole, rightFoot, 22f * (1f - takeoffTime / JumpPushDuration), rightGroundAngle);
            if (!Kicking || !kickLeft) SolveLimb(leftLeg, leftKnee, leftSole.TransformPoint(Vector3.zero), false);
            if (!Kicking || kickLeft) SolveLimb(rightLeg, rightKnee, rightSole.TransformPoint(Vector3.zero), false);
            return;
        }
        visual.localPosition = Vector3.Lerp(visual.localPosition, new Vector3(0f, -0.025f, 0f), blend);
        float fold = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.025f, 0.16f, airborneTime))
            * Mathf.Lerp(0.7f, 1f, Mathf.Sin(Mathf.Clamp01(jumpProgress) * Mathf.PI)) * (1f - 0.9f * descent);
        float horizontal = Mathf.Clamp(velocity.x / moveSpeed, -1f, 1f) * visual.localScale.x;
        float trail = -horizontal * 0.14f * (1f - descent) + horizontal * 0.24f * descent;
        float asymmetry = Mathf.Abs(horizontal) * 0.10f * fold;
        Vector3 leftTarget = leftLeg.position + visual.TransformVector(new Vector3(-0.14f + trail, -(Proportions.Thigh + Proportions.Shin) * .97f + 0.21f * fold + asymmetry, 0f));
        Vector3 rightTarget = rightLeg.position + visual.TransformVector(new Vector3(0.14f + trail, -(Proportions.Thigh + Proportions.Shin) * .97f + 0.21f * fold - asymmetry * 0.3f, 0f));
        if (!Kicking || !kickLeft) SolveLimb(leftLeg, leftKnee, Vector3.Lerp(leftKnee.Find("Tip").position, leftTarget, blend), false);
        if (!Kicking || kickLeft) SolveLimb(rightLeg, rightKnee, Vector3.Lerp(rightKnee.Find("Tip").position, rightTarget, blend * 0.88f), false);
        float pitch = 18f * ascent * Mathf.SmoothStep(0f, 1f, airborneTime / 0.12f);
        SetFoot(leftSole, Vector2.zero, pitch);
        SetFoot(rightSole, Vector2.zero, pitch * 0.85f);
        leftSole.position = leftKnee.Find("Tip").position - leftSole.TransformVector(Vector3.zero);
        rightSole.position = rightKnee.Find("Tip").position - rightSole.TransformVector(Vector3.zero);
        leftFoot = leftSole.position;
        rightFoot = rightSole.position;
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
            contact = hit.point + hit.normal * GroundOffset;
            angle = Mathf.Atan2(hit.normal.y, hit.normal.x) * Mathf.Rad2Deg - 90f;
            return true;
        }
        contact = new Vector2(x, fallback);
        angle = 0f;
        return false;
    }

    private void UpdateFeet(float velocity, float dt)
    {
        float floor = bodyCollider.bounds.min.y + GroundOffset;
        float facing = visual.localScale.x;
        float speed = Mathf.Abs(velocity), pace = Mathf.Clamp01(speed / moveSpeed);
        bool moving = speed > 0.10f;
        float sustain = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.06f, 0.32f, inputHold));
        running = moving && sustain > 0.55f && speed > 3.2f;
        leftHeelLift = rightHeelLift = 0f;
        if (!feetReady)
        {
            leftContact = SampleContact(transform.position.x - Proportions.Stance * .5f * facing, floor, out leftFoot, out leftGroundAngle);
            rightContact = SampleContact(transform.position.x + Proportions.Stance * .5f * facing, floor, out rightFoot, out rightGroundAngle);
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
        if (IsHitReacting)
        {
            stepping = running = false;
            return;
        }
        float direction = moving ? Mathf.Sign(velocity) : facing;
        if (stepping)
        {
            float phaseBefore = stepTime / stepDuration;
            if (phaseBefore < 0.65f)
            {
                float remaining = Mathf.Max(0f, stepDuration - stepTime - dt);
                bool advancing = Mathf.Abs(move) > 0.01f;
                float desiredSpeed = advancing ? move * moveSpeed : 0f;
                float travelToLanding = FighterKinematics.PredictTravel(velocity, desiredSpeed,
                    advancing ? moveAcceleration : moveDeceleration, remaining);
                float landingX = transform.position.x + travelToLanding + (advancing
                    ? desiredSpeed * stepDuration * 0.5f : (steppingLeft ? -0.26f : 0.26f) * facing);
                if (SampleContact(landingX, stepTo.y, out var target, out var angle))
                {
                    stepTo = Vector2.Lerp(stepTo, target, 1f - Mathf.Exp(-10f * dt));
                    stepGroundAngle = angle;
                }
            }
            stepTime = Mathf.Min(stepDuration, stepTime + dt);
            float phase = stepTime / stepDuration;
            float travel = FighterKinematics.StepBlend(phase);
            Vector2 foot = Vector2.Lerp(stepFrom, stepTo, travel);
            float arc = 64f * phase * phase * phase * Mathf.Pow(1f - phase, 3f);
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
        float plannedDuration = actionTime > 0f ? 0.19f : Mathf.Lerp(0.30f, 0.19f, pace);
        float intendedSpeed = Mathf.Abs(move) > 0.01f ? move * moveSpeed : 0f;
        float lead = moving ? FighterKinematics.PredictTravel(velocity, intendedSpeed,
            Mathf.Abs(move) > 0.01f ? moveAcceleration : moveDeceleration, plannedDuration)
            + intendedSpeed * plannedDuration * 0.5f : 0f;
        Vector2 leftTarget, rightTarget;
        float leftAngle, rightAngle;
        bool leftGround = SampleContact(transform.position.x + (moving ? lead : -Proportions.Stance * .5f * facing), floor, out leftTarget, out leftAngle);
        bool rightGround = SampleContact(transform.position.x + (moving ? lead : Proportions.Stance * .5f * facing), floor, out rightTarget, out rightAngle);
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
        stepDuration = plannedDuration;
        stepClearance = Mathf.Lerp(0.035f, 0.075f, sustain) * Mathf.Lerp(0.6f, 1f, pace);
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
        Vector3 leftAnkle = leftSole.TransformPoint(Vector3.zero);
        Vector3 rightAnkle = rightSole.TransformPoint(Vector3.zero);
        float floor = running ? bodyCollider.bounds.min.y + GroundOffset : Mathf.Min(leftFoot.y, rightFoot.y);
        float leftReach = FighterKinematics.LegReach(leftKnee.localPosition.magnitude, leftKnee.Find("Tip").localPosition.magnitude);
        float rightReach = FighterKinematics.LegReach(rightKnee.localPosition.magnitude, rightKnee.Find("Tip").localPosition.magnitude);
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

    private void SolveLimb(Transform upper, Transform lower, Vector2 endpoint, bool arm)
    {
        Vector2 target = upper.parent.InverseTransformPoint(endpoint) - upper.localPosition;
        float a = lower.localPosition.magnitude;
        float b = lower.Find("Tip").localPosition.magnitude;
        float distance = Mathf.Clamp(target.magnitude, Mathf.Sqrt(a * a + b * b
            + 2f * a * b * Mathf.Cos((arm ? 150f : FighterKinematics.MaximumKneeBend) * Mathf.Deg2Rad)),
            arm ? a + b - 0.002f : FighterKinematics.LegReach(a, b));
        float bend = Mathf.Acos(Mathf.Clamp((distance * distance - a * a - b * b) / (2f * a * b), -1f, 1f));
        float sign = arm ? 1f : -1f;
        float angle = Mathf.Atan2(target.x, -target.y)
            - sign * Mathf.Atan2(b * Mathf.Sin(bend), a + b * Mathf.Cos(bend));
        float upperAngle = angle * Mathf.Rad2Deg;
        if (!arm) upperAngle = Mathf.Clamp(Mathf.DeltaAngle(0f, upperAngle), -Proportions.HipRotationLimit, Proportions.HipRotationLimit);
        upper.localRotation = Quaternion.Euler(0f, 0f, upperAngle);
        lower.localRotation = Quaternion.Euler(0f, 0f, sign * bend * Mathf.Rad2Deg);
    }
}
