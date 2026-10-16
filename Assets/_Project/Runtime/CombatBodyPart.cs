using UnityEngine;

namespace StickCombat
{
    public sealed class CombatBodyPart : MonoBehaviour
    {
        public CombatFighter fighter;
        public int index;
        public Rigidbody2D body;
        public HingeJoint2D joint;
        public int CombatIndex { get { return index >= 11 ? parentIndex : index; } }
        public int parentIndex = -1;
        public float restAngle;
        public Vector2 spawnLocal;
        public float spawnAngle;
        public Color baseColor;
        public SpriteRenderer visual;
        public float hitFlash;
        public bool grounded;
        public float supportMin;
        public float supportMax;
        public float groundHeight;
        public Vector2 groundNormal;
        public Vector2 sampledVelocity;
        public float sampledAngularVelocity;
        public Vector2 sampledCenter;
        private readonly ContactPoint2D[] groundContacts = new ContactPoint2D[12];

        public void Sample()
        {
            sampledVelocity = body.linearVelocity;
            sampledAngularVelocity = body.angularVelocity * Mathf.Deg2Rad;
            sampledCenter = body.worldCenterOfMass;
            SampleGround();
        }

        public void SampleGround()
        {
            grounded = false;
            supportMin = float.PositiveInfinity;
            supportMax = float.NegativeInfinity;
            groundHeight = 0;
            groundNormal = Vector2.zero;
            int supports = 0;
            int count = body.GetContacts(groundContacts);
            for (int i = 0; i < count; i++)
            {
                var contact = groundContacts[i];
                bool environment = contact.collider.GetComponent<CombatBodyPart>() == null || contact.otherCollider.GetComponent<CombatBodyPart>() == null;
                if (!environment || contact.point.y >= body.worldCenterOfMass.y || contact.normal.y <= 0.45f) continue;
                grounded = true;
                supportMin = Mathf.Min(supportMin, contact.point.x);
                supportMax = Mathf.Max(supportMax, contact.point.x);
                groundHeight += contact.point.y;
                groundNormal += contact.normal;
                supports++;
            }
            if (supports > 0) { groundHeight /= supports; groundNormal.Normalize(); }
        }

        // shortcut: pre-step velocity approximates impact; capture pre-solver state if competitive accuracy is required.
        public Vector2 VelocityAt(Vector2 point)
        {
            Vector2 offset = point - sampledCenter;
            return sampledVelocity + new Vector2(-offset.y, offset.x) * sampledAngularVelocity;
        }

        private void OnCollisionEnter2D(Collision2D collision) { Collect(collision); }
        private void OnCollisionStay2D(Collision2D collision) { Collect(collision); }

        private void Collect(Collision2D collision)
        {
            var other = collision.collider.GetComponent<CombatBodyPart>();
            if (other != null && other.fighter == fighter) return;
            for (int i = 0; i < collision.contactCount; i++)
            {
                var contact = collision.GetContact(i);
                if (other == null)
                {
                    if (contact.point.y < body.worldCenterOfMass.y && contact.normal.y > 0.45f) grounded = true;
                    continue;
                }
                fighter.lab.Collect(this, other, contact.point, -contact.normal);
            }
        }

        private void LateUpdate()
        {
            hitFlash = Mathf.Max(0, hitFlash - Time.unscaledDeltaTime);
            visual.color = hitFlash > 0 ? Color.white : baseColor;
        }
    }
}
