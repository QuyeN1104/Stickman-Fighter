using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StickmanLocomotionVerification
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;

    public static string Verify() => VerifyCombatFootwork();

    public static string VerifyCombatFootwork()
    {
        var original = GameObject.Find("Stickman").GetComponents<MonoBehaviour>()
            .First(c => c.GetType().Name == "StickmanController");
        var scene = SceneManager.CreateScene("Combat Footwork Verification", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
        int samples = 0;
        float maxDrift = 0f, tapDistance = 0f, longestAdvance = 0f;
        try
        {
            var floor = new GameObject("Combat Test Floor", typeof(BoxCollider2D));
            SceneManager.MoveGameObjectToScene(floor, scene);
            floor.transform.position = new Vector3(0f, -0.25f, 0f);
            floor.GetComponent<BoxCollider2D>().size = new Vector2(100f, 0.5f);
            foreach (int rate in new[] { 30, 60, 120 })
            {
                float dt = 1f / rate;
                // A: moving punches start synchronously and alter the first rendered pose.
                using (var rig = new Rig(original, scene, Vector2.up * 1.11f))
                {
                    for (int i = 0; i < rate / 2; i++) rig.Tick(1f, dt);
                    var before = rig.Bones.Select(t => t.localRotation).ToArray();
                    rig.Skill("Punch");
                    Check(Read<float>(rig.Controller, "actionTime") > 0.6f, "A: moving punch waited for locomotion.");
                    float x = rig.Body.position.x;
                    rig.Tick(1f, dt);
                    Check(Read<float>(rig.Controller, "actionTime") > 0f && rig.Body.linearVelocity.x > 4f,
                        "A: movement cancelled the punch or stopped root momentum.");
                    Check(rig.Bones.Select((t, i) => Quaternion.Angle(before[i], t.localRotation)).Max() > 0.05f,
                        "A: first rendered frame did not respond.");
                    bool extended = false;
                    for (int i = 0; i < rate / 2; i++)
                    {
                        rig.Tick(1f, dt);
                        float t = 0.64f - Read<float>(rig.Controller, "actionTime");
                        if (t >= 0.16f && t <= 0.21f)
                        {
                            var elbow = Read<Transform>(rig.Controller, Read<bool>(rig.Controller, "leftPunch") ? "leftElbow" : "rightElbow");
                            extended |= Mathf.Abs(Mathf.DeltaAngle(0f, elbow.localEulerAngles.z)) < 35f;
                        }
                        Validate(rig); samples++;
                    }
                    Check(extended, "A: moving punch did not approach full extension at impact.");
                    Check(rig.Body.position.x > x + 1.5f, "A: punch forced the character to idle.");
                }
                // B/C: taps stay compact; continued intent develops longer, low steps.
                using (var rig = new Rig(original, scene, Vector2.up * 1.11f))
                {
                    for (int i = 0; i < rate / 2; i++) rig.Tick(0f, dt);
                    Vector2 initialLeft = Read<Vector2>(rig.Controller, "leftFoot"), initialRight = Read<Vector2>(rig.Controller, "rightFoot");
                    float maxLift = 0f;
                    for (int i = 0; i < rate; i++)
                    {
                        rig.Tick(i * dt < 0.05f ? 1f : 0f, dt);
                        maxLift = Mathf.Max(maxLift, Read<Vector2>(rig.Controller, "leftFoot").y - 0.09f,
                            Read<Vector2>(rig.Controller, "rightFoot").y - 0.09f);
                        Validate(rig); samples++;
                    }
                    float distance = Mathf.Max(Vector2.Distance(initialLeft, Read<Vector2>(rig.Controller, "leftFoot")),
                        Vector2.Distance(initialRight, Read<Vector2>(rig.Controller, "rightFoot")));
                    tapDistance = Mathf.Max(tapDistance, distance);
                    Check(distance < 0.40f && maxLift < 0.08f, $"B: tap caused a full running step: distance={distance}, lift={maxLift}");
                    Check(Read<float>(rig.Controller, "recoveryGuard") > 0.99f, "B: tap lost combat guard.");
                    for (int i = 0; i < rate; i++)
                    {
                        bool oldL = Read<bool>(rig.Controller, "leftContact"), oldR = Read<bool>(rig.Controller, "rightContact");
                        Vector2 left = Read<Vector2>(rig.Controller, "leftFoot"), right = Read<Vector2>(rig.Controller, "rightFoot");
                        rig.Tick(1f, dt);
                        maxDrift = Mathf.Max(maxDrift, oldL && Read<bool>(rig.Controller, "leftContact")
                            ? Vector2.Distance(left, Read<Vector2>(rig.Controller, "leftFoot")) : 0f,
                            oldR && Read<bool>(rig.Controller, "rightContact") ? Vector2.Distance(right, Read<Vector2>(rig.Controller, "rightFoot")) : 0f);
                        if (Read<bool>(rig.Controller, "stepping"))
                            longestAdvance = Mathf.Max(longestAdvance, Vector2.Distance(Read<Vector2>(rig.Controller, "stepFrom"), Read<Vector2>(rig.Controller, "stepTo")));
                        Check(Mathf.Max(Read<Vector2>(rig.Controller, "leftFoot").y, Read<Vector2>(rig.Controller, "rightFoot").y) < 0.22f,
                            "C: sustained movement used exaggerated knee lifting.");
                        Check(rig.Visual.position.y > 0.80f, "C: support overreach caused a deep locomotion lunge.");
                        Validate(rig); samples++;
                    }
                    Check(Read<float>(rig.Controller, "inputHold") > 0.8f && longestAdvance > distance + 0.2f,
                        "C: sustained movement did not lengthen its steps.");
                }
                // D: release then kick starts during deceleration, using a dedicated supporting leg.
                using (var rig = new Rig(original, scene, Vector2.up * 1.11f))
                {
                    for (int i = 0; i < rate / 2; i++) rig.Tick(1f, dt);
                    rig.Tick(0f, dt);
                    Check(rig.Body.linearVelocity.x > 0f, "D: setup already reached idle.");
                    rig.Skill("Kick");
                    Check(Read<float>(rig.Controller, "actionTime") > 0.69f, "D: kick did not activate immediately.");
                    bool struck = false;
                    for (int i = 0; i < rate; i++)
                    {
                        rig.Tick(0f, dt);
                        if (Read<float>(rig.Controller, "actionTime") > 0.40f && Read<float>(rig.Controller, "actionTime") < 0.49f)
                        {
                            var hip = Read<Transform>(rig.Controller, Read<bool>(rig.Controller, "kickLeft") ? "leftLeg" : "rightLeg");
                            var foot = Read<Transform>(rig.Controller, Read<bool>(rig.Controller, "kickLeft") ? "leftSole" : "rightSole");
                            Check((foot.position.x - hip.position.x) * rig.Visual.localScale.x > 0.80f,
                                "D: kick never extended toward the target.");
                            struck = true;
                        }
                        Validate(rig); samples++;
                    }
                    Check(struck, "D: kick impact was missing.");
                }
                // E/F/G: reverse+punch, aerial attack, irregular taps without gait resets.
                using (var rig = new Rig(original, scene, Vector2.up * 1.11f))
                {
                    for (int i = 0; i < rate / 3; i++) rig.Tick(-1f, dt);
                    rig.Tick(1f, dt);
                    rig.Skill("Punch");
                    float strikeFacing = rig.Visual.localScale.x;
                    rig.Tick(1f, dt);
                    Check(Read<float>(rig.Controller, "actionTime") > 0.5f, "E: reversal blocked the punch.");
                    for (int i = 0; i < rate; i++)
                    {
                        rig.Tick(0f, dt);
                        if (Read<float>(rig.Controller, "actionTime") > 0f)
                            Check(rig.Visual.localScale.x == strikeFacing, "E: reversal mirrored an active strike.");
                        Validate(rig); samples++;
                    }
                    Write(rig.Controller, "lastJumpPressed", Time.time);
                    Write(rig.Controller, "jumpHeld", true);
                    for (int i = 0; i < 6; i++) rig.Tick(0f, 0.02f);
                    Check(!Read<bool>(rig.Controller, "grounded"), "F: setup did not jump.");
                    rig.Skill("Punch");
                    rig.Tick(0f, dt);
                    Check(Read<float>(rig.Controller, "actionTime") > 0.5f && !Read<bool>(rig.Controller, "grounded"),
                        "F: airborne pose blocked the attack.");
                    for (int i = 0; i < rate * 2; i++)
                    {
                        float input = i % 13 < 3 ? 1f : i % 17 < 4 ? -1f : 0f;
                        rig.Tick(input, dt);
                        Validate(rig); samples++;
                    }
                }
                // Preserve protected attack frames and the existing late input buffer.
                using (var rig = new Rig(original, scene, Vector2.up * 1.11f))
                {
                    for (int i = 0; i < rate / 2; i++) rig.Tick(0f, dt);
                    rig.Skill("Punch");
                    rig.Tick(0f, dt);
                    float protectedTime = Read<float>(rig.Controller, "actionTime");
                    rig.Skill("Kick");
                    Check(Read<float>(rig.Controller, "actionTime") == protectedTime && !Read<bool>(rig.Controller, "actionQueued"),
                        "Protected strike was cancelled by another action.");
                    while (Read<float>(rig.Controller, "actionTime") > 0.15f) rig.Tick(0f, dt);
                    rig.Skill("Kick");
                    Check(Read<bool>(rig.Controller, "actionQueued"), "Late skill input was not buffered.");
                    for (int i = 0; i < rate / 4; i++) rig.Tick(0f, dt);
                    Check(Read<bool>(rig.Controller, "Kicking"), "Buffered kick did not follow the punch directly.");
                }
            }
            Check(maxDrift < 0.002f, $"Supporting feet slid: {maxDrift}");
            return $"PASS: required A-G scenarios at 30/60/120 FPS, {samples} checked frames, immediate Punch/Kick activation, first-frame pose response, pose capture, compact taps ({tapDistance:F3}), adaptive longer steps ({longestAdvance:F3}), low clearance, stance stability (drift {maxDrift:F6}), reversal/aerial attacks, protected frames and late input buffering.";
        }
        finally
        {
            foreach (var root in scene.GetRootGameObjects()) UnityEngine.Object.DestroyImmediate(root);
            SceneManager.UnloadSceneAsync(scene);
        }
    }

    private static void Validate(Rig rig)
    {
        foreach (var bone in rig.Bones)
            Check(Mathf.Abs(Vector3.Distance(bone.position, bone.Find("Tip").position)
                - bone.Find("Tip").localPosition.magnitude) < 0.0001f, "A bone changed length.");
        foreach (string side in new[] { "left", "right" })
        {
            var knee = Read<Transform>(rig.Controller, side + "Knee");
            var foot = Read<Transform>(rig.Controller, side + "Sole");
            Check(Mathf.Abs(Mathf.DeltaAngle(0f, knee.localEulerAngles.z)) <= 145.1f, "Knee exceeded its constraint.");
            float error = Vector2.Distance(knee.Find("Tip").position, foot.TransformPoint(new Vector3(-0.10f, 0.035f, 0f)));
            Check(error < 0.003f, $"Ankle detached: {side}, error={error}, body={rig.Root.transform.position}");
        }
        Check(rig.Visual.position.y > 0.45f, "Balance collapsed toward the floor.");
    }

    public static string VerifyControls()
    {
        var original = GameObject.Find("Stickman").GetComponents<MonoBehaviour>()
            .First(c => c.GetType().Name == "StickmanController");
        var scene = SceneManager.CreateScene("Combat UI Verification", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
        try
        {
            using (var rig = new Rig(original, scene, Vector2.up * 1.11f))
            {
                Write(rig.Controller, "controls", Read<UnityEngine.InputSystem.InputActionAsset>(original, "controls"));
                rig.Root.SetActive(true);
                typeof(StickmanController).GetMethod("CreateCombatButtons", Fields).Invoke(rig.Controller, null);
                var canvas = Read<GameObject>(rig.Controller, "punchCanvas");
                try
                {
                    Check(canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>() != null
                        && UnityEngine.EventSystems.EventSystem.current != null, "Combat UI is not interactive.");
                    foreach (string name in new[] { "Kick", "Punch" })
                    {
                        var button = canvas.transform.Find(name + " Button").GetComponent<UnityEngine.UI.Button>();
                        var rect = button.GetComponent<RectTransform>();
                        var label = button.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                        Check(rect.sizeDelta.x > 0f && rect.sizeDelta.y > 0f && button.interactable
                            && button.GetComponent<UnityEngine.UI.Image>().raycastTarget, name + " control is not visible or interactive.");
                        Check(label.font != null && label.text.Contains(name.ToUpperInvariant()), name + " label is missing.");
                        Write(rig.Controller, "actionTime", 0f);
                        button.onClick.Invoke();
                        Check(Read<float>(rig.Controller, "actionTime") > 0.6f
                            && Read<object>(rig.Controller, "activeSkill").ToString() == name, name + " button is not wired to its skill.");
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(canvas); }
            }
            return "PASS: Punch and Kick buttons, labels, shared font, anchors, raycaster, EventSystem, active public handlers and action wiring.";
        }
        finally
        {
            foreach (var root in scene.GetRootGameObjects()) UnityEngine.Object.DestroyImmediate(root);
            SceneManager.UnloadSceneAsync(scene);
        }
    }

    public static string VerifyJumps()
    {
        var original = GameObject.Find("Stickman").GetComponents<MonoBehaviour>()
            .First(c => c.GetType().Name == "StickmanController");
        var scene = SceneManager.CreateScene("Jump Verification", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
        int samples = 0;
        float fullHeight = 0f, hopHeight = 0f, fullImpact = 0f, hopImpact = 0f;
        float fullCompression = 0f, hopCompression = 0f;
        try
        {
            var floor = new GameObject("Jump Floor", typeof(BoxCollider2D));
            SceneManager.MoveGameObjectToScene(floor, scene);
            floor.transform.position = new Vector3(0f, -0.25f, 0f);
            floor.GetComponent<BoxCollider2D>().size = new Vector2(100f, 0.5f);
            using (var rig = new Rig(original, scene, Vector2.up * 1.15f))
            {
                for (int i = 0; i < 30; i++) rig.Tick(0f, 0.02f);
                Check(!Read<bool>(rig.Controller, "jumpGuard"), "Initial floor settling incorrectly entered jump guard.");
            }
            foreach (int rate in new[] { 30, 60, 120 })
            foreach (int style in new[] { 0, 1, 2, 3 })
            {
                using (var rig = new Rig(original, scene, Vector2.up * 1.11f))
                {
                    float dt = 1f / rate;
                    for (int i = 0; i < rate / 2; i++) rig.Tick(0f, dt);
                    if (style == 1) for (int i = 0; i < rate / 3; i++) rig.Tick(1f, dt);
                    float groundY = rig.Body.position.y, peak = groundY;
                    bool prepared = false, launched = false, apex = false, landed = false;
                    float launchDelay = 0f, impact = 0f, compression = 0f;
                    Vector2 leftPlant = Vector2.zero, rightPlant = Vector2.zero;
                    float apexKnee = 0f, descentKnee = 180f, takeoffKnee = 180f;
                    Write(rig.Controller, "lastJumpPressed", Time.time);
                    for (int i = 0; i < rate * 2; i++)
                    {
                        float input = style == 1 ? 1f : style == 2 ? -1f : 0f;
                        Write(rig.Controller, "jumpHeld", style != 3 || i * dt < 0.09f);
                        bool oldLeftContact = Read<bool>(rig.Controller, "leftContact"), oldRightContact = Read<bool>(rig.Controller, "rightContact");
                        var oldLeftFoot = Read<Vector2>(rig.Controller, "leftFoot");
                        var oldRightFoot = Read<Vector2>(rig.Controller, "rightFoot");
                        rig.Tick(input, dt);
                        float vy = rig.Body.linearVelocity.y;
                        bool ground = Read<bool>(rig.Controller, "grounded");
                        float windup = Read<float>(rig.Controller, "jumpWindup");
                        if (windup > 0f)
                        {
                            prepared = true;
                            Check(ground && Mathf.Abs(vy) < 0.1f, "Anticipation detached from the floor.");
                        }
                        if (!launched && vy > 1f)
                        {
                            launched = true;
                            launchDelay = (i + 1) * dt;
                            Check(launchDelay <= 0.085f, "Anticipation delayed the jump too long.");
                        }
                        peak = Mathf.Max(peak, rig.Body.position.y);
                        if (ground || Read<float>(rig.Controller, "takeoffTime") > 0f)
                        {
                            Check(!oldLeftContact || !Read<bool>(rig.Controller, "leftContact")
                                || Vector2.Distance(oldLeftFoot, Read<Vector2>(rig.Controller, "leftFoot")) < 0.002f,
                                "Left support foot slid during jump preparation or push-off.");
                            Check(!oldRightContact || !Read<bool>(rig.Controller, "rightContact")
                                || Vector2.Distance(oldRightFoot, Read<Vector2>(rig.Controller, "rightFoot")) < 0.002f,
                                "Right support foot slid during jump preparation or push-off.");
                        }
                        if (launched && !ground)
                        {
                            Check(!landed, "Holding Jump repeated the jump after landing.");
                            Check(!Read<bool>(rig.Controller, "leftContact") || Read<float>(rig.Controller, "takeoffTime") > 0f,
                                "Left foot remained planted in flight.");
                            Check(!Read<bool>(rig.Controller, "rightContact") || Read<float>(rig.Controller, "takeoffTime") > 0f,
                                "Right foot remained planted in flight.");
                            if (style == 2) Check(rig.Visual.localScale.x > 0f, "Backward jump flipped its facing in the air.");
                            float progress = Read<float>(rig.Controller, "jumpProgress");
                            Check(progress >= 0f && progress <= 1f, "Jump progress left its normalized range.");
                            float knee = Mathf.Abs(Mathf.DeltaAngle(0f, Read<Transform>(rig.Controller, "leftKnee").localEulerAngles.z));
                            if (Read<float>(rig.Controller, "airborneTime") < 0.10f)
                                takeoffKnee = Mathf.Min(takeoffKnee, knee);
                            if (Mathf.Abs(vy) < 1.5f) { apex = true; apexKnee = Mathf.Max(apexKnee, knee); }
                            if (vy < -3f && rig.Body.position.y < groundY + 0.45f)
                                descentKnee = Mathf.Min(descentKnee, knee);
                        }
                        if (launched && ground)
                        {
                            if (!landed)
                            {
                                landed = true;
                                impact = Read<float>(rig.Controller, "landingStrength");
                                leftPlant = Read<Vector2>(rig.Controller, "leftFoot");
                                rightPlant = Read<Vector2>(rig.Controller, "rightFoot");
                            }
                            if (style == 0 || style == 3)
                            {
                                if (Read<float>(rig.Controller, "landingTime") > Read<float>(rig.Controller, "landingDuration") * 0.55f)
                                {
                                    Check(Vector2.Distance(leftPlant, Read<Vector2>(rig.Controller, "leftFoot")) < 0.002f
                                        && Vector2.Distance(rightPlant, Read<Vector2>(rig.Controller, "rightFoot")) < 0.002f,
                                        "Landing feet slid during compression.");
                                }
                                compression = Mathf.Min(compression, rig.Visual.position.y - rig.Body.position.y);
                            }
                        }
                        foreach (var bone in rig.Bones)
                            Check(Mathf.Abs(Vector3.Distance(bone.position, bone.Find("Tip").position)
                                - bone.Find("Tip").localPosition.magnitude) < 0.0001f, "Jump stretched a bone.");
                        foreach (string side in new[] { "left", "right" })
                        {
                            var knee = Read<Transform>(rig.Controller, side + "Knee");
                            var sole = Read<Transform>(rig.Controller, side + "Sole");
                            Check(Mathf.Abs(Mathf.DeltaAngle(0f, knee.localEulerAngles.z)) < 145.1f, "Jump exceeded knee limits.");
                            Check(Vector2.Distance(knee.Find("Tip").position, sole.TransformPoint(new Vector3(-0.10f, 0.035f, 0f))) < 0.003f,
                                "Jump ankle detached from foot.");
                        }
                        Check(Mathf.Abs(Mathf.DeltaAngle(0f, Read<Transform>(rig.Controller, "neck").eulerAngles.z)) < 20f,
                            "Jump lost head stabilization.");
                        samples++;
                    }
                    Check(prepared && launched && apex && landed, $"Missing jump phase at {rate} FPS / style {style}.");
                    Check(descentKnee < apexKnee, "Legs did not extend before landing.");
                    if (style == 0 || style == 3)
                        Check(takeoffKnee < 30f, $"Takeoff did not extend the supporting leg: {takeoffKnee}");
                    if (style == 0 || style == 3)
                    {
                        Check(Read<bool>(rig.Controller, "jumpGuard") && Read<float>(rig.Controller, "recoveryGuard") > 0.99f,
                            "Stationary jump did not recover to combat guard.");
                        var neck = Read<Transform>(rig.Controller, "neck");
                        Check(Vector2.Distance(Read<Transform>(rig.Controller, "leftElbow").Find("Tip").position, neck.position) < 0.32f,
                            "Recovery guard did not raise the fist.");
                    }
                    else Check(Mathf.Abs(rig.Body.linearVelocity.x) > 5f, "Landing stopped horizontal momentum.");
                    if (style == 0) { fullHeight = peak - groundY; fullImpact = impact; fullCompression = compression; }
                    if (style == 3) { hopHeight = peak - groundY; hopImpact = impact; hopCompression = compression; }
                }
                if (style == 3)
                {
                    Check(fullHeight > hopHeight + 0.20f && fullImpact > hopImpact + 0.05f,
                        "Short hop was not lower and lighter than the held jump.");
                    Check(fullCompression < hopCompression - 0.015f, $"Hard landing did not compress more than short hop: {fullCompression}/{hopCompression} at {rate} FPS.");
                }
            }
            using (var rig = new Rig(original, scene, Vector2.up * 1.11f))
            {
                for (int i = 0; i < 30; i++) rig.Tick(0f, 0.02f);
                floor.SetActive(false);
                for (int i = 0; i < 3; i++) rig.Tick(0f, 0.02f);
                Write(rig.Controller, "lastGrounded", Time.time - 0.05f);
                Write(rig.Controller, "lastJumpPressed", Time.time);
                Write(rig.Controller, "jumpHeld", true);
                rig.Tick(0f, 0.02f);
                Check(rig.Body.linearVelocity.y > 5f && Read<float>(rig.Controller, "jumpWindup") == 0f,
                    "Coyote jump was delayed or lost.");
                floor.SetActive(true);
            }
            using (var rig = new Rig(original, scene, Vector2.up * 1.11f))
            {
                for (int i = 0; i < 30; i++) rig.Tick(0f, 0.02f);
                Write(rig.Controller, "lastJumpPressed", Time.time);
                Write(rig.Controller, "jumpHeld", true);
                for (int i = 0; i < 6; i++) rig.Tick(0f, 0.02f);
                float rising = rig.Body.linearVelocity.y;
                Write(rig.Controller, "lastJumpPressed", Time.time);
                rig.Tick(0f, 0.02f);
                Check(rig.Body.linearVelocity.y < rising, "Airborne jump repeated before landing.");
                Write(rig.Controller, "lastJumpPressed", float.NegativeInfinity);
                Write(rig.Controller, "actionQueued", true);
                rig.Tick(0f, 0.02f);
                Check(Read<float>(rig.Controller, "actionTime") > 0f, "Air attack did not blend with jump.");
                for (int i = 0; i < 70 && !(rig.Body.linearVelocity.y < -1f && rig.Body.position.y < 1.55f); i++)
                    rig.Tick(0f, 0.02f);
                Check(rig.Body.linearVelocity.y < -1f, "Buffered-jump setup did not descend.");
                Write(rig.Controller, "lastJumpPressed", Time.time);
                bool buffered = false;
                for (int i = 0; i < 8; i++)
                {
                    rig.Tick(0f, 0.02f);
                    buffered |= rig.Body.linearVelocity.y > 5f;
                }
                Check(buffered, "Landing jump buffer was lost during anticipation.");
            }
            return $"PASS: {samples} jump frames at 30/60/120 FPS; standing, running, backward and short-hop variations; compact anticipation, ascent/apex/descent, fixed bones and foot IK, planted landing, impact-scaled recovery, preserved momentum, coyote time, jump buffering, no held/double jump, air attack blending and combat guard. Full jump height={fullHeight:F2}, hop={hopHeight:F2}; impact={fullImpact:F2}/{hopImpact:F2}.";
        }
        finally
        {
            foreach (var root in scene.GetRootGameObjects()) UnityEngine.Object.DestroyImmediate(root);
            SceneManager.UnloadSceneAsync(scene);
        }
    }

    public static string Preview() => RenderPreview(false);
    public static string PreviewJump() => RenderPreview(true);
    public static string PreviewCombat() => RenderPreview(false, true);

    private static string RenderPreview(bool jumpPreview, bool combatPreview = false)
    {
        var original = GameObject.Find("Stickman").GetComponents<MonoBehaviour>()
            .First(c => c.GetType().Name == "StickmanController");
        var scene = SceneManager.CreateScene("Locomotion Preview", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
        var cameraObject = new GameObject("Preview Camera", typeof(Camera));
        var camera = cameraObject.GetComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = true;
        camera.orthographicSize = jumpPreview || combatPreview ? 2.9f : 1.65f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.95f, 0.94f, 0.91f);
        camera.cullingMask = 1 << 31;
        int width = jumpPreview || combatPreview ? 512 : 400, height = jumpPreview || combatPreview ? 640 : 440;
        var render = RenderTexture.GetTemporary(width, height, 24);
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        var active = RenderTexture.active;
        camera.targetTexture = render;
        string output = combatPreview ? "Screenshots/combat-footwork-frames" : jumpPreview ? "Screenshots/jump-frames" : "Screenshots/locomotion-frames";
        System.IO.Directory.CreateDirectory(output);
        try
        {
            var floor = new GameObject("Preview Floor", typeof(BoxCollider2D));
            SceneManager.MoveGameObjectToScene(floor, scene);
            floor.transform.position = new Vector3(0f, -0.25f, 0f);
            floor.GetComponent<BoxCollider2D>().size = new Vector2(100f, 0.5f);
            var floorArt = new GameObject("Floor Art", typeof(SpriteRenderer));
            floorArt.layer = 31;
            floorArt.transform.SetParent(floor.transform, false);
            var floorSource = GameObject.Find("Ground").GetComponent<SpriteRenderer>();
            var floorRenderer = floorArt.GetComponent<SpriteRenderer>();
            floorRenderer.sprite = floorSource.sprite;
            floorRenderer.color = floorSource.color;
            floorArt.transform.localScale = new Vector3(100f / floorSource.sprite.bounds.size.x, 0.5f / floorSource.sprite.bounds.size.y, 1f);
            using (var rig = new Rig(original, scene, Vector2.up * 1.11f))
            {
                for (int i = 0; i < 30; i++) rig.Tick(0f, 1f / 30f);
                for (int frame = 0; frame < (jumpPreview || combatPreview ? 240 : 120); frame++)
                {
                    float input = jumpPreview ? (frame >= 60 && frame < 130 ? 1f : frame >= 200 && frame < 230 ? -1f : 0f)
                        : frame < 10 ? 0f : frame < 40 ? 0.25f : frame < 66 ? 1f : frame < 78 ? 0f : frame < 108 ? -1f : 0f;
                    if (combatPreview)
                    {
                        input = frame >= 10 && frame < 12 ? 1f
                            : frame >= 35 && frame < 85 ? 1f
                            : frame >= 120 && frame < 132 ? -1f
                            : frame >= 132 && frame < 156 ? 1f
                            : frame >= 210 && frame % 13 < 3 ? 1f
                            : frame >= 210 && frame % 17 < 4 ? -1f : 0f;
                        if (frame == 58 || frame == 133 || frame == 183) rig.Skill("Punch");
                        if (frame == 86) rig.Skill("Kick");
                        if (frame == 175) Write(rig.Controller, "lastJumpPressed", Time.time);
                        Write(rig.Controller, "jumpHeld", frame >= 175 && frame < 198);
                    }
                    if (jumpPreview)
                    {
                        if (frame == 15 || frame == 80 || frame == 140 || frame == 200)
                            Write(rig.Controller, "lastJumpPressed", Time.time);
                        Write(rig.Controller, "jumpHeld", frame >= 15 && frame < 45 || frame >= 80 && frame < 110
                            || frame >= 140 && frame < 144 || frame >= 200 && frame < 230);
                    }
                    rig.Tick(input, 1f / 30f);
                    var snapshot = UnityEngine.Object.Instantiate(rig.Visual.gameObject);
                    snapshot.transform.SetPositionAndRotation(rig.Visual.position, rig.Visual.rotation);
                    snapshot.transform.localScale = rig.Visual.lossyScale;
                    snapshot.SetActive(true);
                    foreach (var joint in snapshot.GetComponentsInChildren<Transform>()) joint.gameObject.layer = 31;
                    try
                    {
                        camera.transform.position = new Vector3(rig.Visual.position.x + 0.1f, jumpPreview || combatPreview ? 2.6f : 1.4f, -10f);
                        camera.Render();
                        RenderTexture.active = render;
                        texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                        texture.Apply();
                        System.IO.File.WriteAllBytes($"{output}/{frame:D3}.png", texture.EncodeToPNG());
                    }
                    finally { UnityEngine.Object.DestroyImmediate(snapshot); }
                }
            }
            if (combatPreview) return "Rendered 240 frames: micro step, advancing punch, braking kick, reversal punch, aerial punch, irregular taps.";
            return jumpPreview ? "Rendered 240 frames: standing jump, running jump, short hop, backward jump."
                : "Rendered 120 frames: idle, walk, run, brake, reverse, settle.";
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(render);
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(cameraObject);
            foreach (var root in scene.GetRootGameObjects()) UnityEngine.Object.DestroyImmediate(root);
            SceneManager.UnloadSceneAsync(scene);
        }
    }

    private sealed class Rig : IDisposable
    {
        public readonly GameObject Root, PhysicsBody;
        public readonly StickmanController Controller;
        public readonly Rigidbody2D Body;
        public readonly Transform Visual;
        public readonly Transform[] Bones;
        private readonly PhysicsScene2D physics;
        private readonly MethodInfo animate, fixedUpdate;
        private float accumulator;

        public Rig(MonoBehaviour original, Scene scene, Vector2 position)
        {
            physics = scene.GetPhysicsScene2D();
            Root = new GameObject("Verification Rig");
            Root.SetActive(false);
            SceneManager.MoveGameObjectToScene(Root, scene);
            Root.transform.position = position;
            var originalVisual = Read<Transform>(original, "visual");
            Visual = UnityEngine.Object.Instantiate(originalVisual, Root.transform, false);
            Visual.localPosition = Vector3.zero;
            Visual.localRotation = Quaternion.identity;
            Visual.localScale = Vector3.one;
            Controller = Root.AddComponent<StickmanController>();
            Write(Controller, "visual", Visual);
            foreach (string name in new[] { "hips", "chest", "waist", "neck", "leftArm", "rightArm", "leftElbow", "rightElbow",
                "leftLeg", "rightLeg", "leftKnee", "rightKnee", "leftSole", "rightSole" })
            {
                string path = UnityEditor.AnimationUtility.CalculateTransformPath(Read<Transform>(original, name), originalVisual);
                Write(Controller, name, Visual.Find(path));
            }
            Write(Controller, "leftShoulderRest", Read<Vector3>(original, "leftShoulderRest"));
            Write(Controller, "rightShoulderRest", Read<Vector3>(original, "rightShoulderRest"));
            Write(Controller, "groundFilter", Read<ContactFilter2D>(original, "groundFilter"));
            typeof(StickmanController).GetMethod("ConfigureHands", Fields).Invoke(Controller, null);
            Write(Controller, "leftHipRest", Read<Vector3>(original, "leftHipRest"));
            Write(Controller, "rightHipRest", Read<Vector3>(original, "rightHipRest"));
            PhysicsBody = new GameObject("Verification Physics", typeof(Rigidbody2D), typeof(CapsuleCollider2D));
            SceneManager.MoveGameObjectToScene(PhysicsBody, scene);
            Body = PhysicsBody.GetComponent<Rigidbody2D>();
            Body.position = position;
            Body.gravityScale = 3f;
            Body.constraints = RigidbodyConstraints2D.FreezeRotation;
            var collider = PhysicsBody.GetComponent<CapsuleCollider2D>();
            collider.size = new Vector2(0.65f, 2.5f);
            collider.offset = new Vector2(0f, 0.15f);
            collider.sharedMaterial = original.GetComponent<CapsuleCollider2D>().sharedMaterial;
            Write(Controller, "body", Body);
            Write(Controller, "bodyCollider", collider);
            Bones = new[] { "leftArm", "rightArm", "leftElbow", "rightElbow", "leftLeg", "rightLeg", "leftKnee", "rightKnee" }
                .Select(n => Read<Transform>(Controller, n)).ToArray();
            animate = typeof(StickmanController).GetMethod("AnimatePose", Fields);
            fixedUpdate = typeof(StickmanController).GetMethod("FixedUpdate", Fields);
        }

        public void Skill(string name)
        {
            var request = typeof(StickmanController).GetMethod("RequestSkill", Fields);
            request.Invoke(Controller, new[] { Enum.Parse(request.GetParameters()[0].ParameterType, name) });
        }

        public void Tick(float input, float dt)
        {
            Write(Controller, "move", input);
            accumulator += dt;
            while (accumulator >= Time.fixedDeltaTime - 0.00001f)
            {
                fixedUpdate.Invoke(Controller, null);
                physics.Simulate(Time.fixedDeltaTime);
                accumulator -= Time.fixedDeltaTime;
            }
            Root.transform.position = Body.position;
            animate.Invoke(Controller, new object[] { dt, Body.linearVelocity });
        }

        public void Dispose()
        {
            UnityEngine.Object.DestroyImmediate(Root);
            UnityEngine.Object.DestroyImmediate(PhysicsBody);
        }
    }

    private static T Read<T>(object target, string name) => (T)(target.GetType().GetField(name, Fields)?.GetValue(target)
        ?? target.GetType().GetProperty(name, Fields).GetValue(target));
    private static void Write<T>(object target, string name, T value) => target.GetType().GetField(name, Fields).SetValue(target, value);
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
