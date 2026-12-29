using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Members.PSW._01.Code.CombatSystem
{
    /// <summary>
    /// 범위 안의 콜라이더를 찾는다. Physics2D의 OverlapAll과 달리 매번 배열을 새로 만들지 않는다.
    /// using으로 받아서 다 쓴 목록을 돌려준다. 피해를 주다가 다른 판정이 겹쳐 불려도 목록이 섞이지 않는다.
    /// </summary>
    public static class OverlapQuery
    {
        public static PooledObject<List<Collider2D>> Circle(Vector2 center, float radius, LayerMask mask, out List<Collider2D> hits)
        {
            PooledObject<List<Collider2D>> handle = ListPool<Collider2D>.Get(out hits);
            Physics2D.OverlapCircle(center, radius, GetFilter(mask), hits);
            return handle;
        }

        public static PooledObject<List<Collider2D>> Box(Vector2 center, Vector2 size, float angle, LayerMask mask, out List<Collider2D> hits)
        {
            PooledObject<List<Collider2D>> handle = ListPool<Collider2D>.Get(out hits);
            Physics2D.OverlapBox(center, size, angle, GetFilter(mask), hits);
            return handle;
        }

        private static ContactFilter2D GetFilter(LayerMask mask)
        {
            ContactFilter2D filter = new() { useTriggers = Physics2D.queriesHitTriggers };
            filter.SetLayerMask(mask);
            return filter;
        }
    }
}
