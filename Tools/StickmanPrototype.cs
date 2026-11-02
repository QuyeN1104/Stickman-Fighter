using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

public static class StickmanPrototype
{
    private const string ScenePath = "Assets/Scenes/StickmanPrototype.unity";
    private static readonly Color Ink = new Color(0.10f, 0.12f, 0.15f);
    private static Sprite circle, square;

    public static string Build()
    {
        Check(!Application.isPlaying, "Stop Play mode before creating the prototype.");
        Check(!System.IO.File.Exists(ScenePath), "Prototype scene already exists; refusing to overwrite it.");
        Check(!Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty),
            "Save your open scenes before creating the prototype.");
        const string sprites = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/";
        circle = AssetDatabase.LoadAssetAtPath<Sprite>(sprites + "Circle.png");
        square = AssetDatabase.LoadAssetAtPath<Sprite>(sprites + "Square.png");
        var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        Check(circle && square && controls, "Required built-in sprites or input actions are missing.");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 3f, -10f);
        var camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.95f, 0.94f, 0.91f);

        var material = new PhysicsMaterial2D("Stickman No Friction") { friction = 0f, bounciness = 0f };
        AssetDatabase.CreateAsset(material, "Assets/Scenes/StickmanNoFriction.physicsMaterial2D");
        Solid("Ground", new Vector2(0f, -0.25f), new Vector2(15f, 0.5f), Ink, material);
        var wallColor = new Color(0.72f, 0.73f, 0.72f);
        Solid("Left Wall", new Vector2(-7.25f, 3f), new Vector2(0.25f, 6f), wallColor, material);
        Solid("Right Wall", new Vector2(7.25f, 3f), new Vector2(0.25f, 6f), wallColor, material);

        var player = new GameObject("Stickman");
        player.transform.position = new Vector3(0f, 1.15f, 0f);
        var body = player.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 3f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var collider = player.AddComponent<CapsuleCollider2D>();
        collider.size = new Vector2(0.65f, 2.5f);
        collider.offset = new Vector2(0f, 0.15f);
        collider.sharedMaterial = material;

        var visual = Pivot("Visual", player.transform, Vector2.zero);
        var waist = Pivot("Waist", visual, Vector2.zero);
        Part("Torso", waist, square, new Vector2(0f, 0.38f), new Vector2(0.22f, 0.83f), Ink, 1);
        Part("Waist Joint", waist, circle, Vector2.zero, new Vector2(0.22f, 0.22f), Ink, 1);
        Part("Torso Cap", waist, circle, new Vector2(0f, 0.795f), new Vector2(0.22f, 0.22f), Ink, 1);
        var neck = Pivot("Neck", waist, new Vector2(0f, 0.85f));
        Part("Sprite", neck, square, Vector2.zero, new Vector2(0.18f, 0.2f), Ink, 1);
        Part("Joint", neck, circle, Vector2.zero, new Vector2(0.18f, 0.18f), Ink, 1);
        var head = Part("Head", neck, circle, new Vector2(0f, 0.25f), new Vector2(0.5f, 0.5f), Ink, 3);
        Part("Eye", head, circle, new Vector2(0.23f, 0.06f), new Vector2(0.12f, 0.12f), Color.white, 4);

        var leftLeg = Limb("Left Leg", visual, new Vector2(-0.07f, 0f), 0.51f, 0);
        var leftKnee = Limb("Left Knee", leftLeg, new Vector2(0f, -0.51f), 0.51f, 0);
        var rightLeg = Limb("Right Leg", visual, new Vector2(0.07f, 0f), 0.51f, 2);
        var rightKnee = Limb("Right Knee", rightLeg, new Vector2(0f, -0.51f), 0.51f, 2);
        var leftArm = Limb("Left Arm", waist, new Vector2(-0.06f, 0.68f), 0.40f, 0);
        var leftElbow = Limb("Left Elbow", leftArm, new Vector2(0f, -0.40f), 0.37f, 0);
        var rightArm = Limb("Right Arm", waist, new Vector2(0.06f, 0.68f), 0.40f, 2);
        var rightElbow = Limb("Right Elbow", rightArm, new Vector2(0f, -0.40f), 0.37f, 2);
        leftArm.localRotation = Quaternion.Euler(0f, 0f, -10f);
        rightArm.localRotation = Quaternion.Euler(0f, 0f, 10f);
        leftElbow.localRotation = Quaternion.Euler(0f, 0f, 20f);
        rightElbow.localRotation = Quaternion.Euler(0f, 0f, 25f);

        var controller = player.AddComponent<StickmanController>();
        var serialized = new SerializedObject(controller);
        var names = new[] { "controls", "visual", "waist", "neck", "leftArm", "rightArm", "leftElbow", "rightElbow", "leftLeg", "rightLeg", "leftKnee", "rightKnee" };
        var values = new UnityEngine.Object[] { controls, visual, waist, neck, leftArm, rightArm, leftElbow, rightElbow, leftLeg, rightLeg, leftKnee, rightKnee };
        for (int i = 0; i < names.Length; i++)
            serialized.FindProperty(names[i]).objectReferenceValue = values[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Check(EditorSceneManager.SaveScene(scene, ScenePath), "Could not save the prototype scene.");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
            .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player;
        SceneView.lastActiveSceneView?.Frame(new Bounds(new Vector3(0f, 2f, 0f), new Vector3(16f, 9f, 1f)), false);
        return "Created " + ScenePath + ". Move: A/D or Left/Right. Jump: Space. Existing gamepad bindings also work.";
    }

    private static Transform Pivot(string name, Transform parent, Vector2 position)
    {
        var joint = new GameObject(name).transform;
        joint.SetParent(parent, false);
        joint.localPosition = position;
        return joint;
    }

    private static Transform Part(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size, Color color, int order)
    {
        var part = Pivot(name, parent, position);
        part.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
        var renderer = part.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = order;
        return part;
    }

    private static Transform Limb(string name, Transform parent, Vector2 position, float length, int order)
    {
        var joint = Pivot(name, parent, position);
        Part("Sprite", joint, square, new Vector2(0f, -length / 2f), new Vector2(0.18f, length), Ink, order);
        Part("Joint", joint, circle, Vector2.zero, new Vector2(0.18f, 0.18f), Ink, order);
        Part("Tip", joint, circle, new Vector2(0f, -length), new Vector2(0.18f, 0.18f), Ink, order);
        return joint;
    }

    private static void Solid(string name, Vector2 position, Vector2 size, Color color, PhysicsMaterial2D material)
    {
        var shape = Part(name, null, square, position, size, color, -1);
        shape.gameObject.AddComponent<BoxCollider2D>().sharedMaterial = material;
    }

    public static async Task<string> Verify()
    {
        Check(Application.isPlaying, "Enter Play mode in StickmanPrototype before running verification.");
        var player = GameObject.Find("Stickman");
        Check(player && player.GetComponent<StickmanController>(), "Stickman controller is missing.");
        var body = player.GetComponent<Rigidbody2D>();
        var visual = player.transform.Find("Visual");
        var floor = GameObject.Find("Ground").GetComponent<Collider2D>();
        Check(body.bodyType == RigidbodyType2D.Dynamic, "Character must use dynamic Rigidbody2D physics.");
        Check(player.GetComponentsInChildren<SpriteRenderer>().Length >= 10, "Character sprites are missing.");
        var previousSettings = InputSystem.settings;
        var testSettings = UnityEngine.Object.Instantiate(previousSettings);
        testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testSettings;
        var keyboard = InputSystem.AddDevice<Keyboard>("StickmanVerification");
        var start = body.position;
        float previousCaptureDeltaTime = Time.captureDeltaTime;
        // Keep simulated input timing consistent when the Editor renders slowly.
        Time.captureDeltaTime = 0.04f;
        try
        {
            await Wait(0.25f);
            float groundY = body.position.y;
            Check(Mathf.Abs(body.linearVelocity.y) < 0.05f, "Character did not settle on the floor.");
            float x = body.position.x;
            Keys(keyboard, Key.D);
            await Wait(0.35f);
            Check(body.position.x > x + 0.8f && visual.localScale.x > 0f, "D did not move/facing right: start=" + x + ", position=" + body.position + ", velocity=" + body.linearVelocity);
            Keys(keyboard);
            await Wait(0.2f);
            Check(Mathf.Abs(body.linearVelocity.x) < 0.05f, "Character did not stop after release.");
            x = body.position.x;
            Keys(keyboard, Key.A);
            await Wait(0.35f);
            Check(body.position.x < x - 0.8f && visual.localScale.x < 0f, "A did not move/facing left.");
            x = body.position.x;
            Keys(keyboard, Key.LeftArrow);
            await Wait(0.2f);
            Check(body.position.x < x - 0.5f, "Left Arrow did not move left.");
            Keys(keyboard);
            await Wait(0.2f);
            x = body.position.x;
            Keys(keyboard, Key.RightArrow);
            await Wait(0.3f);
            Check(body.position.x > x + 0.5f, "Right Arrow did not move right.");
            Keys(keyboard);
            await Wait(0.2f);

            Keys(keyboard, Key.Space);
            await Wait(0.16f);
            Check(body.position.y > groundY + 0.5f && body.linearVelocity.y > 0f, "Space did not jump.");
            await Wait(1f);
            Check(Mathf.Abs(body.position.y - groundY) < 0.05f, "Holding Space repeated the jump or landing failed.");
            Keys(keyboard);
            await Wait(0.08f);
            Keys(keyboard, Key.Space);
            await Wait(0.16f);
            Keys(keyboard);
            await Wait(0.04f);
            float before = body.linearVelocity.y;
            Keys(keyboard, Key.Space);
            await Wait(0.06f);
            Check(body.linearVelocity.y < before - 0.2f, "Character can jump again in midair.");
            Keys(keyboard);
            await Wait(1f);

            floor.enabled = false;
            await Awaitable.NextFrameAsync();
            Keys(keyboard, Key.Space);
            await Wait(0.06f);
            Check(body.linearVelocity.y > 5f, "Coyote-time jump failed after leaving the floor: position=" + body.position + ", velocity=" + body.linearVelocity);
            floor.enabled = true;
            Keys(keyboard);
            await Wait(1f);

            Keys(keyboard, Key.Space);
            await Wait(0.18f);
            Keys(keyboard);
            float deadline = Time.time + 2f;
            while (!(body.linearVelocity.y < -1f && body.position.y < groundY + 0.6f))
            {
                Check(Time.time < deadline, "Buffered jump setup never approached the floor.");
                await Awaitable.NextFrameAsync();
            }
            Keys(keyboard, Key.Space);
            await Wait(0.15f);
            Check(body.linearVelocity.y > 2f, "Jump pressed before landing was not buffered.");
            Keys(keyboard);
            await Wait(1f);

            Keys(keyboard, Key.D);
            await Wait(1.8f);
            Check(body.position.x > 6f && body.position.x < 7.2f, "Character escaped the arena wall.");
            Keys(keyboard, Key.D, Key.Space);
            await Wait(0.18f);
            Check(body.position.y > groundY + 0.5f, "Character could not jump beside a wall.");
            Keys(keyboard, Key.D);
            await Wait(0.05f);
            before = body.linearVelocity.y;
            Keys(keyboard, Key.D, Key.Space);
            await Wait(0.06f);
            Check(body.linearVelocity.y < before - 0.2f, "Wall contact incorrectly allowed a midair jump.");
            Keys(keyboard, Key.D);
            await Wait(1f);
            Check(Mathf.Abs(body.position.y - groundY) < 0.05f, "Character stuck to the wall instead of landing.");
            return "PASS: A/D, arrows, facing, braking, jumping, landing, no held-repeat/double/wall jumps, coyote time, jump buffer, arena collision.";
        }
        finally
        {
            Time.captureDeltaTime = previousCaptureDeltaTime;
            floor.enabled = true;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = previousSettings;
            UnityEngine.Object.Destroy(testSettings);
            body.position = start;
            body.linearVelocity = Vector2.zero;
        }
    }

    private static void Keys(Keyboard keyboard, params Key[] keys)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
    }

    private static async Task Wait(float seconds)
    {
        float end = Time.time + seconds;
        while (Time.time < end - 0.0001f)
            await Awaitable.NextFrameAsync();
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
