using System.Collections.Generic;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    /// <summary>네모난 범위 안의 대상을 때리고 밀어낸다.</summary>
    public static class BoxHit
    {
        /// <summary>실제로 피해를 입혔으면 true. 무적이라 막혔으면 밀어내지도 않는다.</summary>
        public static bool TryHit(Vector2 center, Vector2 size, LayerMask whatIsTarget, int damage, Vector2 knockback)
        {
            bool isHit = false;

            using var _ = OverlapQuery.Box(center, size, 0f, whatIsTarget, out List<Collider2D> hits);
            foreach (Collider2D hit in hits)
            {
                if (!hit.TryGetComponent(out HealthModule health) || health.IsDead) continue;

                int before = health.Health;
                health.CastDamage(damage);
                if (health.Health >= before) continue;

                ConeArea.Knockback(health, knockback);
                isHit = true;
            }

            return isHit;
        }
    }
}
