using UnityEngine;

namespace Members.PSW._01.Code.CombatSystem
{
    public class AttackModule : MonoBehaviour
    {
        [SerializeField] private LayerMask whatIsTarget;
        [SerializeField] private float hitRange;

        public void ChangeHitRange(float range)
        {
            hitRange = range;
        }
        
        public bool TryAttack(Vector2 pos, int damage)
        {
            bool isHit = false;
            Collider2D[] hits = Physics2D.OverlapCircleAll(pos, hitRange, whatIsTarget);

            foreach(var hit in hits)
            {
                if(hit.TryGetComponent(out HealthModule healthModule))
                {
                    if(healthModule.IsDead)
                        continue;
                    
                    healthModule.CastDamage(damage);
                    isHit =  true;
                }
            }

            return isHit;
        }
    }
}
