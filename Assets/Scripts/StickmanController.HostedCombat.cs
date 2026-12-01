using StickFighter;
using UnityEngine;

public sealed partial class StickmanController
{
    public bool RequestHostedAttack(bool kick, float duration)
    {
        if (!externalControl || !isActiveAndEnabled || IsHitReacting || IsDashing || actionTime > .18f
            || float.IsNaN(duration) || float.IsInfinity(duration)
            || duration < MoveValidator.MinDuration || duration > MoveValidator.MaxDuration) return false;
        queuedHostedDuration = duration;
        RequestSkill(kick ? CombatSkill.Kick : CombatSkill.Punch);
        return true;
    }

    public void FaceHosted(float worldX)
    {
        if (externalControl && !hostedAuthoredAttack && !IsHitReacting && actionTime <= 0f
            && Mathf.Abs(worldX - transform.position.x) > .1f)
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

    public int GetHostedStrikePoints(bool kick, bool authored, Vector2[] points)
    {
        if (points == null || points.Length < 4)
            throw new System.ArgumentException("Strike point storage needs four entries.", nameof(points));
        if (!kick)
        {
            points[0] = (authored ? rightWrist : leftPunch ? leftWrist : rightWrist).TransformPoint(new Vector3(0, -FighterProportions.HandCenterOffset, 0));
            if (!authored) return 1;
            points[1] = leftWrist.TransformPoint(new Vector3(0, -FighterProportions.HandCenterOffset, 0));
            return 2;
        }
        points[0] = (authored || !kickLeft ? rightKnee : leftKnee).Find("Tip").position;
        if (!authored) return 1;
        points[1] = leftKnee.Find("Tip").position;
        return 2;
    }

    public void ApplyHostedPose(float[] angles, float weight)
    {
        if (!externalControl || angles == null || angles.Length != poseChannels.Length) return;
        if (hostedAuthoredAttack)
        {
            // Keep the unkeyed parent and hand joints in rig space while the clip owns the pose.
            visual.localRotation = hips.localRotation = Quaternion.identity;
            leftWrist.localRotation = rightWrist.localRotation = Quaternion.identity;
            leftArm.localPosition = leftShoulderRest;
            rightArm.localPosition = rightShoulderRest;
            leftLeg.localPosition = leftHipRest;
            rightLeg.localPosition = rightHipRest;
        }
        for (int i = 0; i < poseChannels.Length; i++)
        {
            float angle = angles[i];
            if (i == 6 || i == 9) angle = Mathf.Clamp(angle, -Proportions.HipRotationLimit, Proportions.HipRotationLimit);
            if (i == 7 || i == 10) angle = Mathf.Clamp(angle, -FighterKinematics.MaximumKneeBend,
                hostedAuthoredAttack ? 0f : -FighterKinematics.MinimumKneeBend);
            poseChannels[i].localRotation = Quaternion.Slerp(poseChannels[i].localRotation,
                restRotations[i] * Quaternion.Euler(0, 0, angle), Mathf.Clamp01(weight));
        }
        chest.localRotation = Quaternion.Slerp(chest.localRotation, Quaternion.identity, Mathf.Clamp01(weight));
        // Authored feet follow the prototype shins; normal gait continues to own planted feet outside attacks.
        leftSole.position = Vector3.Lerp(leftSole.position, leftKnee.Find("Tip").position, Mathf.Clamp01(weight));
        rightSole.position = Vector3.Lerp(rightSole.position, rightKnee.Find("Tip").position, Mathf.Clamp01(weight));
        bool plantGuard = HostedGuarding && grounded;
        FitFeetToBodyBase(plantGuard);
        if (plantGuard)
        {
            float floor = bodyCollider.bounds.min.y + GroundOffset;
            leftFoot = leftSole.position; rightFoot = rightSole.position;
            leftContact = leftFoot.y <= floor + .02f; rightContact = rightFoot.y <= floor + .02f;
            feetReady = true; stepping = false;
        }
        else if (hostedAuthoredAttack && grounded)
        {
            float floor = bodyCollider.bounds.min.y + GroundOffset;
            float lowest = Mathf.Min(leftKnee.Find("Tip").position.y, rightKnee.Find("Tip").position.y);
            if (lowest < floor) visual.position += Vector3.up * (floor - lowest);
        }
    }

    private void FitFeetToBodyBase(bool plant)
    {
        var leftTip = leftKnee.Find("Tip");
        var rightTip = rightKnee.Find("Tip");
        // Use the rendered body transform so interpolation cannot leave the feet one physics step behind.
        var localBase = bodyCollider.offset + Vector2.down * (bodyCollider.size.y * .5f);
        float floor = transform.TransformPoint(localBase).y + GroundOffset;
        float correction = floor - Mathf.Min(leftTip.position.y, rightTip.position.y);
        if (!plant && correction <= 0f) return;
        visual.position += Vector3.up * correction;
        leftSole.position = leftTip.position;
        rightSole.position = rightTip.position;
    }

    public void SetHostedAuthoredAttack(bool playing) => hostedAuthoredAttack = playing;

    public void CancelHostedInput(bool keepAuthoredAttack = false)
    {
        if (!externalControl) return;
        CancelDash();
        move = 0f; jumpHeld = false;
        lastJumpPressed = float.NegativeInfinity;
        queuedHostedDuration = 0f;
        attackCarryRemaining = 0f;
        jumpWindup = 0f;
        actionQueued = false;
        HostedGuarding = false;
        if (keepAuthoredAttack) return;
        hostedAuthoredAttack = false;
        actionTime = hostedDuration = 0f;
        if (!IsKnockedOut) hitTime = hitDuration = hitStrength = 0f;
    }

    public void ReceiveHostedImpact(int damage, float impulse, float direction)
    {
        ReceiveDirectionalImpact(damage, impulse, new Vector2(direction, 0f), false);
    }

    public void ReceiveDirectionalImpact(int damage, float impulse, Vector2 direction, bool knockout,
        bool keepAuthoredAttack = false)
    {
        if (!externalControl || !isActiveAndEnabled || !FinitePoint(direction)) return;
        CombatImpact impact = CombatImpact.Evaluate(damage, impulse, body.mass);
        if (impact.Duration <= 0f) return;
        CancelHostedInput(keepAuthoredAttack && !knockout);
        hitTime = hitDuration = impact.Duration;
        hitStrength = impact.Strength;
        hitDirection = direction.x < 0f ? -1f : 1f;
        hitSlidePosition = transform.position;
        Vector2 desired = ImpactMotion.Velocity(damage, impulse, body.mass, direction, knockout);
        float vertical = body.linearVelocity.y;
        if (knockout)
        {
            IsKnockedOut = true; knockoutAge = 0f; knockoutVisualRest = visual.localPosition;
            desired.x = Mathf.Clamp(desired.x, -maximumKnockoutSpeed, maximumKnockoutSpeed);
            // Keep falling momentum, but never retain a large jumping velocity after a KO.
            vertical = vertical < -.2f ? vertical : Mathf.Min(maximumKnockoutLift, desired.y);
        }
        body.AddForce(new Vector2(desired.x - body.linearVelocity.x, vertical - body.linearVelocity.y) * body.mass,
            ForceMode2D.Impulse);
    }

    public bool TryHostedContact(Vector2 from, Vector2 to, Collider2D target, float radius,
        out Vector2 center, out Vector2 contact)
    {
        center = contact = from;
        if (target == null || !target.enabled || !target.gameObject.activeInHierarchy
            || !FinitePoint(from) || !FinitePoint(to) || float.IsNaN(radius) || float.IsInfinity(radius) || radius < 0f)
            return false;
        contact = target.ClosestPoint(from);
        if (Vector2.Distance(from, contact) <= radius) return true;
        Vector2 delta = to - from;
        float distance = delta.magnitude;
        if (distance < 0.0001f) return false;
        var filter = new ContactFilter2D { useTriggers = false };
        int count = Physics2D.CircleCast(from, radius, delta / distance, filter, strikeHits, distance);
        for (int i = 0; i < count; i++)
        {
            if (strikeHits[i].collider != target) continue;
            center = strikeHits[i].centroid;
            contact = strikeHits[i].point;
            return true;
        }
        return false;
    }

    private static bool FinitePoint(Vector2 point) => !float.IsNaN(point.x) && !float.IsInfinity(point.x)
        && !float.IsNaN(point.y) && !float.IsInfinity(point.y);

    public void ConstrainHostedKick(Collider2D target, StickmanController opponent)
    {
        if (!externalControl || target == null || hostedAuthoredAttack) return;
        Transform upper = kickLeft ? leftLeg : rightLeg;
        Transform lower = kickLeft ? leftKnee : rightKnee;
        Transform sole = kickLeft ? leftSole : rightSole;
        Transform tip = lower.Find("Tip");
        if (!TryOpponentContact(upper.position, tip.position, target, opponent, GroundOffset, out var center)) return;
        SolveLimb(upper, lower, center, false);
        sole.position = tip.position;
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
        if (IsHitReacting) return;
        // Preserve the existing protected attack window and its final 180 ms input buffer.
        if (actionTime > 0f || hostedAuthoredAttack)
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
        // Commit current movement intent before the attack protects its facing.
        UpdateFacing(0f);
        CaptureActionPose();
        activeSkill = skill;
        hostedDuration = queuedHostedDuration;
        actionTime = ActionDuration;
        attackCarrySpeed = externalControl ? Mathf.Clamp(body.linearVelocity.x, -moveSpeed, moveSpeed) : 0f;
        attackCarryRemaining = Mathf.Abs(attackCarrySpeed) > .05f
            ? FighterKinematics.AttackCarryDuration : 0f;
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
            Vector3 hip = (kickLeft ? leftLeg : rightLeg).position;
            float reachScale = (Proportions.Thigh + Proportions.Shin) / 1.02f;
            kickChamber = transform.InverseTransformPoint(hip + visual.TransformVector(new Vector3(.25f, -.48f) * reachScale));
            kickTarget = transform.InverseTransformPoint(hip + visual.TransformVector(new Vector3(.98f, -.10f) * reachScale));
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
        Vector3 peak = new Vector3(0.12f, Proportions.StandingHeight - .085f, 0f)
            + Quaternion.Euler(0f, 0f, -14f) * chest.localPosition
            + Quaternion.Euler(0f, 0f, -18f) * shoulder
            + Quaternion.Euler(0f, 0f, 10f) * Vector3.right * reach;
        punchTarget = new Vector2(peak.x * visual.localScale.x,
            bodyCollider.bounds.min.y + GroundOffset - transform.position.y + peak.y);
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

    public void GetHostedAngles(float[] angles)
    {
        if (angles == null || angles.Length < 12 || poseChannels == null) return;
        for (int i = 0; i < 12; i++)
            angles[i] = Mathf.DeltaAngle(restRotations[i].eulerAngles.z, poseChannels[i].localEulerAngles.z);
    }

    public bool TryBodyContact(Vector2 from, Vector2 to, float radius, out Vector2 contact,
        out HurtRegion region, out float fraction)
    {
        contact = from; region = HurtRegion.Body; fraction = 2f;
        if (!HasHurtRig || !FinitePoint(from) || !FinitePoint(to)) return false;
        float scale = Mathf.Abs(visual.lossyScale.y);
        for (int i = 0; i < hurtStart.Length; i++)
        {
            Vector2 a = hurtStart[i].position, b = hurtEnd[i].position;
            if (i == 4 || i == 6) b = hurtEnd[i].TransformPoint(new Vector3(0, -FighterProportions.HandCenterOffset, 0));
            float bodyRadius = i == 0 ? Proportions.Head * .5f * scale
                : Proportions.Width * (i <= 2 ? .65f : .5f) * scale;
            if (!ContactGeometry.Sweep(from, to, a, b, radius + bodyRadius, out float t) || t >= fraction) continue;
            fraction = t;
            region = i == 0 ? HurtRegion.Head : i <= 2 ? HurtRegion.Body : i <= 6 ? HurtRegion.Arms : HurtRegion.Legs;
            Vector2 center = Vector2.Lerp(from, to, t), line = b - a;
            Vector2 nearest = line.sqrMagnitude < .000001f ? a
                : a + line * Mathf.Clamp01(Vector2.Dot(center - a, line) / line.sqrMagnitude);
            Vector2 normal = center - nearest;
            contact = nearest + (normal.sqrMagnitude < .000001f ? Vector2.right : normal.normalized) * bodyRadius;
        }
        return fraction <= 1f;
    }

    private bool TryOpponentContact(Vector2 from, Vector2 to, Collider2D target, StickmanController opponent,
        float radius, out Vector2 center)
    {
        if (opponent == null || !opponent.HasHurtRig)
            return TryHostedContact(from, to, target, radius, out center, out _);
        bool touching = opponent.TryBodyContact(from, to, radius, out _, out _, out float t);
        center = touching ? Vector2.Lerp(from, to, t) : to;
        return touching;
    }
}
