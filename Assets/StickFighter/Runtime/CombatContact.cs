using UnityEngine;

namespace StickFighter
{
    public sealed class CombatContact : MonoBehaviour
    {
        public PhysicalFighter Owner { get; private set; }
        public JointId Limb { get; private set; }

        public void Configure(PhysicalFighter owner, JointId limb)
        {
            Owner = owner;
            Limb = limb;
        }

        private void OnCollisionEnter2D(Collision2D collision) { Resolve(collision); }
        private void OnCollisionStay2D(Collision2D collision) { Resolve(collision); }

        private void Resolve(Collision2D collision)
        {
            if (Owner == null || collision.contactCount == 0) return;
            var target = collision.collider.GetComponent<CombatContact>();
            if (target != null && target.Owner != null && target.Owner != Owner)
                Owner.TryHit(target.Owner, Limb, collision.GetContact(0).point);
        }
    }
}
