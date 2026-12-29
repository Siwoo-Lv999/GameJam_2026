using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    /// <summary>방 바닥의 높이를 찾는다. 공중 발판은 무시하고, 언덕이 있으면 그 위를 돌려준다.</summary>
    public static class RoomFloor
    {
        private const float Step = 0.5f;
        private const float SearchDistance = 30f;

        public static bool HasArea(Rect area) => area.width > 0f && area.height > 0f;

        public static float GetHeight(Rect area, Vector2 from, LayerMask whatIsGround)
        {
            if (!HasArea(area))
            {
                RaycastHit2D below = Physics2D.Raycast(from + Vector2.up, Vector2.down, SearchDistance, whatIsGround);
                return below ? below.point.y : from.y;
            }

            float x = Mathf.Clamp(from.x, area.xMin + 0.1f, area.xMax - 0.1f);
            float y = area.yMin + 0.1f;
            while (y < area.yMax && Physics2D.OverlapPoint(new Vector2(x, y), whatIsGround))
                y += Step;

            RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, y), Vector2.down, Step * 2f, whatIsGround);
            return hit ? hit.point.y : area.yMin;
        }
    }
}
