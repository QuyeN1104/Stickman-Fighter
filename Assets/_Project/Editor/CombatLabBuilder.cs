using System.IO;
using StickCombat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CombatLabBuilder
{
    private const string Root = "Assets/_Project";
    [MenuItem("Tools/Stick Combat/Create Combat Lab")]
    public static void Create()
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play mode before building the lab.");
        Directory.CreateDirectory(Root + "/Scenes"); Directory.CreateDirectory(Root + "/Content");
        AssetDatabase.Refresh();
        var previousScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (previousScene.isDirty) throw new System.InvalidOperationException("Save the current scene before creating Combat Lab.");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
        var tuning = AssetDatabase.LoadAssetAtPath<CombatTuning>(Root + "/Content/CombatTuning.asset");
        if (tuning == null) { tuning = ScriptableObject.CreateInstance<CombatTuning>(); AssetDatabase.CreateAsset(tuning, Root + "/Content/CombatTuning.asset"); }
        var skills = CreateSkills();
        var circle = Shape("Circle", true); var capsule = Shape("Capsule", false); var square = Shape("Square", false);
        var lab = new GameObject("Combat Lab").AddComponent<CombatLab>();
        var camera = new GameObject("Lab Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        camera.orthographic = true; camera.orthographicSize = 2.8f; camera.backgroundColor = new Color(0.055f, 0.085f, 0.12f); camera.clearFlags = CameraClearFlags.SolidColor;
        camera.transform.position = new Vector3(0, 1.35f, -10); camera.tag = "MainCamera"; lab.gameCamera = camera;
        Ground("Floor", new Vector2(0, -0.2f), new Vector2(14, 0.4f), square);
        Ground("Left Wall", new Vector2(-7, 2.5f), new Vector2(0.3f, 5), square);
        Ground("Right Wall", new Vector2(7, 2.5f), new Vector2(0.3f, 5), square);
        lab.player = Fighter("Player", new Vector2(-1.4f, 0), 1, new Color(0.22f, 0.84f, 0.9f), tuning, skills, circle, capsule);
        lab.dummy = Fighter("Dummy", new Vector2(1.4f, 0), -1, new Color(1, 0.54f, 0.3f), tuning, skills, circle, capsule);
        lab.player.lab = lab.dummy.lab = lab;
        var hud = new GameObject("HUD").AddComponent<CombatHUD>(); hud.lab = lab;
        for (int i = -6; i <= 6; i++)
        {
            var mark = new GameObject("Floor Mark " + i).AddComponent<SpriteRenderer>(); mark.sprite = capsule; mark.color = new Color(0.3f, 0.38f, 0.4f);
            mark.transform.position = new Vector3(i, 0.015f, 0); mark.transform.localScale = new Vector3(0.025f, 0.10f, 1); mark.sortingOrder = 2;
        }
        lab.player.lab = null;
        PrefabUtility.SaveAsPrefabAsset(lab.player.gameObject, Root + "/Content/NormalFighter.prefab");
        lab.player.lab = lab;
        EditorSceneManager.SaveScene(scene, Root + "/Scenes/CombatLab.unity");
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = lab.gameObject;
    }
    public static CombatFighter Fighter(string name, Vector2 spawn, int facing, Color color, CombatTuning tuning, CombatSkill[] skills, Sprite circle, Sprite capsule)
    {
        var root = new GameObject(name); root.transform.position = spawn;
        var f = root.AddComponent<CombatFighter>(); f.initialFacing = facing; f.tuning = tuning; f.skills = skills; f.parts = new CombatBodyPart[13];
        // Endpoints are canonical right-facing rig coordinates; facing mirrors geometry without negative scale.
        Vector2[] a = { new Vector2(0, 1.60f), new Vector2(0, 1.10f), new Vector2(0, 0.92f), new Vector2(-0.04f, 1.5f), new Vector2(0.13f, 1.21f), new Vector2(0.04f, 1.5f), new Vector2(0.21f, 1.20f), new Vector2(-0.09f, 0.97f), new Vector2(-0.13f, 0.54f), new Vector2(0.09f, 0.97f), new Vector2(0.13f, 0.54f), new Vector2(-0.34f, 0.06f), new Vector2(0.06f, 0.06f) };
        Vector2[] b = { new Vector2(0, 1.94f), new Vector2(0, 1.60f), new Vector2(0, 1.12f), new Vector2(0.13f, 1.21f), new Vector2(0.24f, 1.49f), new Vector2(0.21f, 1.20f), new Vector2(0.30f, 1.49f), new Vector2(-0.13f, 0.54f), new Vector2(-0.20f, 0.10f), new Vector2(0.13f, 0.54f), new Vector2(0.20f, 0.10f), new Vector2(-0.06f, 0.06f), new Vector2(0.34f, 0.06f) };
        for (int leg = 0; leg < 2; leg++)
        {
            int thigh = 7 + leg * 2;
            Vector2 knee = CombatLocomotion.SolveKnee(a[thigh], b[thigh + 1], 0.45f, 0.45f, 1);
            b[thigh] = a[thigh + 1] = knee;
        }
        var grip = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(Root + "/Content/FootGrip.physicsMaterial2D");
        if (grip == null)
        {
            grip = new PhysicsMaterial2D("Foot Grip") { friction = 0.9f, bounciness = 0 };
            AssetDatabase.CreateAsset(grip, Root + "/Content/FootGrip.physicsMaterial2D");
        }
        int[] parents = { 1, 2, -1, 1, 3, 1, 5, 2, 7, 2, 9, 8, 10 };
        float[] masses = { 5, 19, 12, 2, 1.5f, 2, 1.5f, 5, 2.7f, 5, 2.7f, 0.8f, 0.8f };
        string[] names = { "Head", "Torso", "Pelvis", "LeftUpperArm", "LeftForearm", "RightUpperArm", "RightForearm", "LeftThigh", "LeftShin", "RightThigh", "RightShin", "LeftFoot", "RightFoot" };
        for (int i = 0; i < f.parts.Length; i++)
        {
            var g = new GameObject(names[i]); g.layer = 2; g.transform.SetParent(root.transform);
            Vector2 center = (a[i] + b[i]) * 0.5f; center.x *= facing;
            float angle = Vector2.SignedAngle(Vector2.up, b[i] - a[i]);
            g.transform.position = spawn + center; g.transform.rotation = Quaternion.Euler(0, 0, (i >= 11 ? -90 : angle * facing));
            var body = g.AddComponent<Rigidbody2D>(); body.mass = masses[i]; body.linearDamping = 0.18f; body.angularDamping = 0.5f; body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = i == 4 || i == 6 || i == 8 || i == 10 || i >= 11 ? CollisionDetectionMode2D.Continuous : CollisionDetectionMode2D.Discrete;
            var part = g.AddComponent<CombatBodyPart>(); part.fighter = f; part.index = i; part.body = body; part.parentIndex = parents[i]; part.restAngle = angle; part.spawnLocal = center; part.spawnAngle = (i >= 11 ? -90 : angle * facing); part.baseColor = i == 3 || i == 4 || i == 7 || i == 8 ? color * 0.78f : color;
            float length = (b[i] - a[i]).magnitude;
            float width = i == 0 ? 0.34f : i == 1 ? 0.26f : i == 2 ? 0.25f : i >= 7 ? 0.12f : 0.105f;
            if (i == 0) g.AddComponent<CircleCollider2D>().radius = width * 0.5f;
            else { var collider = g.AddComponent<CapsuleCollider2D>(); collider.size = new Vector2(width, length + width * 0.5f); if (i >= 11) collider.sharedMaterial = grip; }
            var visual = new GameObject("Visual").AddComponent<SpriteRenderer>(); visual.transform.SetParent(g.transform, false); visual.sprite = i == 0 ? circle : capsule; visual.color = part.baseColor;
            visual.transform.localScale = new Vector3(width, i == 0 ? width : length + width * 0.5f, 1); visual.sortingOrder = 4 + i;
            part.visual = visual; f.parts[i] = part;
        }
        for (int i = 0; i < f.parts.Length; i++)
        {
            if (parents[i] < 0) continue;
            var part = f.parts[i]; var parent = f.parts[parents[i]];
            var joint = part.gameObject.AddComponent<HingeJoint2D>(); joint.connectedBody = parent.body;
            Vector2 anchor = i >= 11 ? b[parents[i]] : a[i]; anchor.x *= facing; anchor += spawn;
            joint.autoConfigureConnectedAnchor = false; joint.anchor = part.transform.InverseTransformPoint(anchor); joint.connectedAnchor = parent.transform.InverseTransformPoint(anchor);
            joint.enableCollision = false; joint.useLimits = true;
            float limit = i <= 1 ? 35 : i >= 11 ? 85 : i == 7 || i == 9 ? 100 : i == 8 || i == 10 ? 160 : 170;
            joint.limits = i == 8 || i == 10 ? CombatLocomotion.KneeLimits(joint.referenceAngle, facing) : new JointAngleLimits2D { min = -limit, max = limit };
            joint.useMotor = true; part.joint = joint;
        }
        return f;
    }
    private static void Ground(string name, Vector2 position, Vector2 size, Sprite sprite)
    {
        var g = new GameObject(name); g.transform.position = position;
        g.AddComponent<BoxCollider2D>().size = size;
        var visual = g.AddComponent<SpriteRenderer>(); visual.sprite = sprite; visual.color = new Color(0.2f, 0.28f, 0.31f); visual.transform.localScale = size;
        // Collider size uses unscaled local units, so keep visual scaling on a child.
        var child = new GameObject("Surface"); child.transform.SetParent(g.transform, false); child.transform.localScale = size;
        var renderer = child.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.color = visual.color;
        g.transform.localScale = Vector3.one; Object.DestroyImmediate(visual);
    }
    private static Sprite Shape(string name, bool circle)
    {
        string path = Root + "/Content/" + name + ".png";
        if (!File.Exists(path))
        {
            const int size = 64; var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size - 0.5f; float dy = (y + 0.5f) / size - 0.5f;
                float d = name == "Square" ? 0 : circle ? Mathf.Sqrt(dx * dx + dy * dy) : Mathf.Sqrt(dx * dx * 0.25f + Mathf.Pow(Mathf.Max(0, Mathf.Abs(dy) - 0.25f), 2));
                texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(((circle ? 0.5f : 0.25f) - d) * size)));
            }
            texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture); AssetDatabase.ImportAsset(path);
        }
        var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 64; importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    private static CombatSkill[] CreateSkills()
    {
        var result = new CombatSkill[4];
        for (int i = 0; i < 4; i++)
        {
            string path = Root + "/Content/" + ((SkillKind)i) + ".asset";
            result[i] = AssetDatabase.LoadAssetAtPath<CombatSkill>(path);
            if (result[i] != null) continue;
            var skill = ScriptableObject.CreateInstance<CombatSkill>(); skill.kind = (SkillKind)i;
            if (i == 0)
            { skill.activeEnd = 0.28f; skill.tracks = new[] { Track(5, 0.42f, 0.11f, 0.20f, -8, 65), Track(6, 0.42f, 0.11f, 0.20f, 23, -140) }; }
            if (i == 1)
            { skill.duration = 0.70f; skill.activeStart = 0.20f; skill.activeEnd = 0.46f; skill.cancelStart = 0.70f; skill.movement = 0.4f; skill.tracks = new[] { Track(5, 0.70f, 0.15f, 0.26f, -30, 45), Track(6, 0.70f, 0.15f, 0.26f, 55, -125) }; }
            if (i == 2)
            { skill.duration = 0.65f; skill.activeStart = 0.10f; skill.activeEnd = 0.46f; skill.cancelStart = 0.65f; skill.attackingPart = 10; skill.movement = 0.3f; skill.tracks = new[] { Track(9, 0.65f, 0.12f, 0.25f, 20, 65), Track(10, 0.65f, 0.12f, 0.25f, -65, -5) }; }
            if (i == 3)
            { skill.duration = 0.3f; skill.activeStart = 0.15f; skill.activeEnd = 0.3f; skill.cancelStart = 0.3f; skill.movement = 0.4f; skill.tracks = new[] { HoldTrack(3, 0.3f, 0.15f, 15), HoldTrack(4, 0.3f, 0.15f, -7), HoldTrack(5, 0.3f, 0.15f, 10), HoldTrack(6, 0.3f, 0.15f, -2) }; }
            AssetDatabase.CreateAsset(skill, path); result[i] = skill;
        }
        return result;
    }
    private static JointTrack Track(int part, float end, float windup, float hit, float prep, float strike)
    { return new JointTrack { part = part, keys = new[] { new AngleKey(0, 0), new AngleKey(windup, prep, CurveMode.Linear), new AngleKey(hit, strike), new AngleKey(end, 0) } }; }
    private static JointTrack HoldTrack(int part, float end, float enter, float angle)
    { return new JointTrack { part = part, keys = new[] { new AngleKey(0, 0), new AngleKey(enter, angle, CurveMode.Hold), new AngleKey(end, angle) } }; }
}
