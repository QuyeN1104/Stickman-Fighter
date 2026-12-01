using StickFighter;
using UnityEngine.InputSystem;
using UnityEngine;

public sealed partial class StickmanController
{
    private float dashRemaining, dashCooldown, dashDirection;
    private bool dashPhysicsStep;
    public bool IsDashing => dashPhysicsStep || dashRemaining > .0001f;
    public float DashCooldownProgress => 1f - Mathf.Clamp01(dashCooldown / FighterKinematics.DashCooldown);
    public bool CanHostedDash => externalControl && isActiveAndEnabled && grounded && !IsKnockedOut && !IsHitReacting
        && !HostedGuarding && !hostedAuthoredAttack && actionTime <= 0f && jumpWindup <= 0f && dashCooldown <= 0f;

    public bool TryHostedDash()
    {
        if (!CanHostedDash) return false;
        dashDirection = Mathf.Abs(move) > .01f ? Mathf.Sign(move) : Facing;
        if (dashDirection != Facing) ChangeFacing(dashDirection);
        dashRemaining = FighterKinematics.DashDuration;
        dashCooldown = FighterKinematics.DashCooldown;
        lastJumpPressed = float.NegativeInfinity;
        return true;
    }

    private void CancelDash()
    {
        if (!IsDashing) return;
        dashRemaining = 0f;
        dashPhysicsStep = false;
        if (body != null) body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
    }

    public void Drive(float axis, bool heldJump, bool pressedJump, bool readDevices = false)
    {
        if (!externalControl || !isActiveAndEnabled) return;
        if (IsHitReacting) { move = 0f; jumpHeld = false; return; }
        if (readDevices)
        {
            axis += moveAction.ReadValue<Vector2>().x;
            heldJump |= jumpAction.IsPressed();
            pressedJump |= jumpAction.WasPressedThisFrame();
        }
        move = float.IsNaN(axis) || float.IsInfinity(axis) ? 0f : Mathf.Clamp(axis, -1f, 1f);
        jumpHeld = heldJump;
        if (pressedJump && !IsDashing) lastJumpPressed = Time.time;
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
        dashPhysicsStep = false;
        Vector2 velocity = body.linearVelocity;
        if (velocity.y <= 0.05f) jumping = false;
        grounded = bodyCollider.IsTouching(groundFilter) && !jumping;
        if (IsKnockedOut)
        {
            velocity.x = Mathf.MoveTowards(velocity.x, 0f, (grounded ? knockoutGroundBraking : 1.5f) * Time.fixedDeltaTime);
            body.linearVelocity = velocity;
            return;
        }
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

        bool reacting = IsHitReacting;
        hitTime = Mathf.Max(0f, hitTime - Time.fixedDeltaTime);
        if (externalControl)
        {
            dashCooldown = Mathf.Max(0f, dashCooldown - Time.fixedDeltaTime);
            if (IsDashing && grounded && !reacting)
            {
                // The exchange runs after this controller, before the same physics step.
                dashPhysicsStep = true;
                velocity.x = dashDirection * FighterKinematics.DashSpeed(dashRemaining);
                dashRemaining = Mathf.Max(0f, dashRemaining - Time.fixedDeltaTime);
                accelerationX = 0f;
                wasGrounded = grounded;
                body.linearVelocity = velocity;
                return;
            }
            dashRemaining = 0f;
        }
        float acceleration = reacting ? CombatImpact.Braking
            : Mathf.Abs(move) > 0.01f ? moveAcceleration : moveDeceleration;
        float targetSpeed = reacting || grounded && Kicking ? 0f : move * moveSpeed * (HostedGuarding ? .4f : 1f);
        if (!reacting && actionTime > 0f && attackCarryRemaining > 0f)
        {
            targetSpeed = FighterKinematics.AttackCarryTarget(targetSpeed, attackCarrySpeed, attackCarryRemaining);
            attackCarryRemaining = Mathf.Max(0f, attackCarryRemaining - Time.fixedDeltaTime);
        }
        float previousSpeed = velocity.x;
        velocity.x = Mathf.MoveTowards(velocity.x, targetSpeed, acceleration * Time.fixedDeltaTime);
        accelerationX = (velocity.x - previousSpeed) / Time.fixedDeltaTime;

        if (!reacting && jumpWindup > 0f)
        {
            jumpWindup = Mathf.Max(0f, jumpWindup - Time.fixedDeltaTime);
            if (jumpWindup <= 0.00001f || !grounded)
                LaunchJump(ref velocity);
        }
        else if (!reacting && actionTime <= 0f && Time.time - lastJumpPressed <= 0.12f && Time.time - lastGrounded <= 0.1f)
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
}
