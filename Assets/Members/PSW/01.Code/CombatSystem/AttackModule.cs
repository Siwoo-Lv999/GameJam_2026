using System.Collections.Generic;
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
        
        public bool TryAttack(Vector2 pos, int damage, System.Action<HealthModule, Vector2> onHit = null)
        {
            bool isHit = false;
            using var _ = OverlapQuery.Circle(pos, hitRange, whatIsTarget, out List<Collider2D> hits);

            foreach(var hit in hits)
            {
                if(hit.TryGetComponent(out HealthModule healthModule))
                {
                    if(healthModule.IsDead)
                        continue;
                    
                    Vector2 point = hit.ClosestPoint(pos);
                    int before = healthModule.Health;
                    healthModule.CastDamage(damage);
                    if (healthModule.Health < before) onHit?.Invoke(healthModule, point);
                    isHit =  true;
                }
            }

            return isHit;
        }
    }
}
