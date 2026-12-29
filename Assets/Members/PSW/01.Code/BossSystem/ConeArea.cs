using System.Collections.Generic;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>부채꼴 안에 있는 살아 있는 대상을 찾는다.</summary>
    public static class ConeArea
    {
        public static void FindTargets(Vector2 origin, Vector2 forward, float length, float angle, LayerMask whatIsTarget,
            List<HealthModule> results)
        {
            results.Clear();

            using var _ = OverlapQuery.Circle(origin, length, whatIsTarget, out List<Collider2D> hits);
            foreach (Collider2D hit in hits)
            {
                if (!hit.TryGetComponent(out HealthModule health) || health.IsDead || results.Contains(health))
                    continue;

                if (Vector2.Angle(forward, (Vector2)hit.bounds.center - origin) <= angle * 0.5f)
                    results.Add(health);
            }
        }

        /// <summary>대상을 튕겨 낸다. 바닥에 붙은 상태로는 속도가 바로 사라지므로 살짝 띄운다.</summary>
        public static void Knockback(HealthModule target, Vector2 velocity)
        {
            if (!target.TryGetComponent(out Rigidbody2D rigid)) return;

            rigid.position += Vector2.up * 0.1f;
            rigid.linearVelocity = velocity;
        }

        public static void DrawGizmo(Transform origin, float length, float angle)
        {
            Vector3 up = Quaternion.Euler(0f, 0f, angle * 0.5f) * origin.right * length;
            Vector3 down = Quaternion.Euler(0f, 0f, -angle * 0.5f) * origin.right * length;

            Gizmos.DrawRay(origin.position, up);
            Gizmos.DrawRay(origin.position, down);
            Gizmos.DrawLine(origin.position + up, origin.position + down);
        }
    }
}
