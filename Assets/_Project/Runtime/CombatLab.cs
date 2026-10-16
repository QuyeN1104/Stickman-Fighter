using System.Collections.Generic;
using UnityEngine;

namespace StickCombat
{
    [DefaultExecutionOrder(-100)]
    public sealed class CombatLab : MonoBehaviour
    {
        public CombatFighter player;
        public CombatFighter dummy;
        public Camera gameCamera;
        public DummyMode dummyMode;
        public bool shakeEnabled = true;
        public bool hapticsEnabled;
        [Range(0, 1)] public float volume = 0.45f;
        public float SimulationTime { get; private set; }
        public int HitCount { get; private set; }
        public int BlockCount { get; private set; }
        public bool Paused { get; private set; }
        public string LastContact { get; private set; } = "Move closer and test a strike";
        public float LastDamage { get; private set; }
        private readonly List<ContactHit> contacts = new List<ContactHit>(32);
        private readonly List<ContactHit> outcomes = new List<ContactHit>(32);
        private int previousPositionIterations;
        private float dummyTimer;
        private float shake;
        private Vector3 cameraVelocity;
        private AudioSource audioSource;
        private AudioClip hitSound;
        private AudioClip blockSound;

        private struct ContactHit
        {
            public CombatBodyPart attack, defend;
            public int instance;
            public Vector2 point;
            public float energy, quality, damage, reaction, drain;
            public bool blocked, broken;
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Application.runInBackground = true;
            Time.fixedDeltaTime = 1f / 60;
            previousPositionIterations = Physics2D.positionIterations;
            // The extra ankle links need tighter position solves during kick contacts.
            Physics2D.positionIterations = 8;
            player.lab = dummy.lab = this;
            foreach (var skill in player.skills)
                if (skill == null || !skill.Validate(out _)) { Debug.LogError("Invalid combat skill content", this); enabled = false; return; }
            IgnoreSelf(player);
            IgnoreSelf(dummy);
            audioSource = gameObject.AddComponent<AudioSource>();
            hitSound = MakeSound(100, 0.10f);
            blockSound = MakeSound(360, 0.07f);
            ResetLab();
        }
        private static void IgnoreSelf(CombatFighter fighter)
        {
            for (int i = 0; i < fighter.parts.Length; i++)
                for (int j = i + 1; j < fighter.parts.Length; j++)
                    Physics2D.IgnoreCollision(fighter.parts[i].GetComponent<Collider2D>(), fighter.parts[j].GetComponent<Collider2D>());
        }
        public CombatFighter Other(CombatFighter fighter) { return fighter == player ? dummy : player; }
        public void ResetLab()
        {
            Time.timeScale = 1;
            Paused = false;
            contacts.Clear(); outcomes.Clear();
            SimulationTime = dummyTimer = 0;
            HitCount = BlockCount = 0;
            player.ResetFighter(); dummy.ResetFighter();
            Physics2D.SyncTransforms();
            LastContact = "READY / " + dummyMode.ToString().ToUpperInvariant();
            LastDamage = 0;
        }
        public void SetPaused(bool paused)
        {
            Paused = paused;
            player.ClearInput(); dummy.ClearInput();
            Time.timeScale = paused ? 0 : 1;
        }
        private void OnApplicationFocus(bool focus) { if (!focus && Application.isPlaying) SetPaused(true); }
        private void OnDestroy() { Time.timeScale = 1; if (previousPositionIterations > 0) Physics2D.positionIterations = previousPositionIterations; if (hitSound != null) Destroy(hitSound); if (blockSound != null) Destroy(blockSound); }

        private void FixedUpdate()
        {
            ResolveContacts();
            if (player.State == FighterState.KO || dummy.State == FighterState.KO) { player.ClearInput(); dummy.ClearInput(); }
            else TickDummy(Time.fixedDeltaTime);
            player.PhysicsTick(Time.fixedDeltaTime);
            dummy.PhysicsTick(Time.fixedDeltaTime);
            SimulationTime += Time.fixedDeltaTime;
        }
        private void TickDummy(float dt)
        {
            dummyTimer -= dt;
            if (dummyMode == DummyMode.Stand) return;
            if (dummyMode == DummyMode.Sparring)
            {
                float distance = Mathf.Abs(player.Position.x - dummy.Position.x);
                dummy.Move = distance > 1.0f ? Mathf.Sign(player.Position.x - dummy.Position.x) * 0.55f : 0;
            }
            if (dummyTimer > 0 || dummy.State != FighterState.Normal && !dummy.GuardActive) return;
            if (dummyMode == DummyMode.Guard)
            {
                dummy.RequestSkill(SkillKind.Guard);
                dummyTimer = dummy.GuardActive ? 1 : 1.5f;
            }
            else
            {
                dummy.RequestSkill(dummyMode == DummyMode.Sparring && Random.value > 0.65f ? SkillKind.Heavy : SkillKind.Jab);
                dummyTimer = 1.5f;
            }
        }
        public void Collect(CombatBodyPart attack, CombatBodyPart defend, Vector2 point, Vector2 normal)
        {
            var a = attack.fighter;
            var d = defend.fighter;
            if (!a.DamageActive || a.CurrentSkill.attackingPart != attack.CombatIndex || a.hitDefenders.Contains(d.GetInstanceID()) || d.State == FighterState.Downed || d.State == FighterState.GettingUp || d.State == FighterState.KO) return;
            Vector2 relative = attack.VelocityAt(point) - defend.VelocityAt(point);
            float speed = Mathf.Max(0, Vector2.Dot(relative, normal.normalized));
            if (speed < a.tuning.minHitSpeed) return;
            Vector2 outward = new Vector2(defend.transform.up.y, -defend.transform.up.x);
            if (Vector2.Dot(outward, Vector2.right * d.Facing) < 0) outward = -outward;
            float quality = Mathf.Clamp01(Vector2.Dot(-relative.normalized, outward));
            bool blocked = d.GuardActive && (defend.index == 4 || defend.index == 6) && quality >= 0.5f;
            float mass = a.parts[attack.CombatIndex].body.mass;
            if (attack.CombatIndex == 8 || attack.CombatIndex == 10) mass += a.parts[attack.CombatIndex == 8 ? 11 : 12].body.mass;
            var hit = new ContactHit { attack = attack, defend = defend, instance = a.Instance, point = point, energy = CombatRules.Energy(mass, speed), blocked = blocked, quality = quality };
            for (int i = 0; i < contacts.Count; i++)
            {
                var old = contacts[i];
                if (old.attack.fighter != a || old.defend.fighter != d || old.instance != hit.instance) continue;
                if (hit.blocked && !old.blocked || hit.blocked == old.blocked && hit.energy > old.energy) contacts[i] = hit;
                return;
            }
            if (contacts.Count < 64) contacts.Add(hit);
            else Debug.LogError("Combat contact capacity exceeded", this);
        }
        private void ResolveContacts()
        {
            outcomes.Clear();
            foreach (var candidate in contacts)
            {
                var hit = candidate;
                var a = hit.attack.fighter;
                var d = hit.defend.fighter;
                if (a.Instance != hit.instance || a.hitDefenders.Contains(d.GetInstanceID())) continue;
                float baseDamage = CombatRules.BaseDamage(hit.energy, a.tuning);
                hit.drain = hit.blocked ? hit.energy * 0.4f * hit.quality : 0;
                hit.broken = hit.blocked && d.Stamina < hit.drain;
                float blockScale = hit.blocked && !hit.broken ? 1 - 0.8f * hit.quality : 1;
                hit.damage = Mathf.Min(a.tuning.maxDamage, baseDamage * CombatRules.Zone(hit.defend.index)) * blockScale;
                hit.reaction = baseDamage * (hit.blocked && !hit.broken ? 0.4f : 1);
                a.hitDefenders.Add(d.GetInstanceID());
                outcomes.Add(hit);
            }
            contacts.Clear();
            foreach (var hit in outcomes)
            {
                hit.defend.fighter.ReceiveHit(hit.damage, hit.reaction, hit.drain, hit.broken, hit.defend);
                HitCount++;
                if (hit.blocked && !hit.broken) BlockCount++;
                LastDamage = hit.damage;
                LastContact = (hit.broken ? "GUARD BREAK" : hit.blocked ? "BLOCK" : "HIT") + " / " + hit.damage.ToString("0.0") + " HP / " + hit.defend.name;
                shake = shakeEnabled ? Mathf.Min(0.08f, hit.damage * 0.003f) : 0;
                audioSource.PlayOneShot(hit.blocked ? blockSound : hitSound, volume);
#if UNITY_ANDROID || UNITY_IOS
                if (hapticsEnabled) Handheld.Vibrate();
#endif
                ImpactPulse.Create(hit.point, hit.blocked ? new Color(0.5f, 0.9f, 1) : new Color(1, 0.8f, 0.3f));
            }
        }
        private void LateUpdate()
        {
            if (gameCamera == null) return;
            var center = (player.Position + dummy.Position) * 0.5f;
            var target = new Vector3(Mathf.Clamp(center.x, -3, 3), 1.35f, -10);
            gameCamera.transform.position = Vector3.SmoothDamp(gameCamera.transform.position, target, ref cameraVelocity, 0.15f, Mathf.Infinity, Time.unscaledDeltaTime);
            if (shake > 0 && !Paused)
            {
                gameCamera.transform.position += new Vector3(Mathf.Sin(Time.unscaledTime * 92), Mathf.Cos(Time.unscaledTime * 77), 0) * shake;
                shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * 0.5f);
            }
            float wanted = Mathf.Clamp(Mathf.Abs(player.Position.x - dummy.Position.x) / Mathf.Max(1, gameCamera.aspect) * 0.65f + 1.5f, 2.6f, 4.5f);
            gameCamera.orthographicSize = Mathf.Lerp(gameCamera.orthographicSize, wanted, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 5));
        }
        private static AudioClip MakeSound(float frequency, float duration)
        {
            int count = Mathf.CeilToInt(22050 * duration);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                samples[i] = (Mathf.Sin(i / 22050f * frequency * (1 - u * 0.5f) * Mathf.PI * 2) * 0.65f + Mathf.Sin(i * 1.731f) * 0.2f) * (1 - u) * (1 - u);
            }
            var clip = AudioClip.Create("Impact " + frequency, count, 1, 22050, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }

    public sealed class ImpactPulse : MonoBehaviour
    {
        private float life;
        private LineRenderer line;
        private Material material;
        public static void Create(Vector2 position, Color color)
        {
            var go = new GameObject("Impact");
            go.transform.position = position;
            var pulse = go.AddComponent<ImpactPulse>();
            pulse.line = go.AddComponent<LineRenderer>();
            pulse.material = new Material(Shader.Find("Sprites/Default"));
            pulse.line.sharedMaterial = pulse.material;
            pulse.line.useWorldSpace = false;
            pulse.line.loop = true;
            pulse.line.positionCount = 16;
            pulse.line.startColor = pulse.line.endColor = color;
            pulse.line.sortingOrder = 20;
        }
        private void Update()
        {
            life += Time.deltaTime;
            float radius = 0.04f + life * 1.5f;
            line.startWidth = line.endWidth = Mathf.Max(0, 0.035f * (1 - life / 0.18f));
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2 / 16;
                line.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius);
            }
            if (life >= 0.18f) Destroy(gameObject);
        }
        private void OnDestroy() { if (material != null) Destroy(material); }
    }
}
