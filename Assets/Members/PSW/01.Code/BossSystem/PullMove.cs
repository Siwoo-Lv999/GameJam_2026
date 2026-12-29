using System.Collections.Generic;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>
    /// 대상을 한 점으로 끌어당긴다. 플레이어가 매 스텝 속도를 다시 정하므로, 속도 대신 위치를 직접 옮긴다.
    /// 플레이어가 움직인 뒤(실행 순서 20 정도)의 FixedUpdate에서 부른다.
    /// </summary>
    public class PullMove
    {
        private readonly List<RaycastHit2D> _hits = new();
        private ContactFilter2D _filter;

        public PullMove(LayerMask whatIsGround)
        {
            _filter.SetLayerMask(whatIsGround);
            _filter.useTriggers = false;
        }

        public void Pull(Rigidbody2D rigid, Vector2 point, float speed)
        {
            Vector2 move = (point - rigid.position).normalized * (speed * Time.fixedDeltaTime);
            rigid.position += GetFreeMove(rigid, new Vector2(move.x, 0f)) + GetFreeMove(rigid, new Vector2(0f, move.y));
        }

        // 벽이나 바닥에 막히는 만큼 줄인다
        private Vector2 GetFreeMove(Rigidbody2D rigid, Vector2 move)
        {
            float distance = move.magnitude;
            if (distance < 0.0001f) return Vector2.zero;

            Vector2 direction = move / distance;
            rigid.Cast(direction, _filter, _hits, distance + Physics2D.defaultContactOffset);

            foreach (RaycastHit2D hit in _hits)
            {
                // 옆으로 끌릴 때 밟고 있는 바닥은 막는 것이 아니다
                if (Vector2.Dot(hit.normal, direction) > -0.1f) continue;
                distance = Mathf.Min(distance, Mathf.Max(hit.distance - Physics2D.defaultContactOffset, 0f));
            }

            return direction * distance;
        }
    }
}
