using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>보스방의 네 꼭짓점 자리를 구한다.</summary>
    public static class RoomCorner
    {
        // 왼쪽 위, 오른쪽 위, 오른쪽 아래, 왼쪽 아래
        private static readonly Vector2[] Directions = { new(-1f, 1f), new(1f, 1f), new(1f, -1f), new(-1f, -1f) };
        private static readonly Vector2 DefaultSize = new(24f, 12f);

        public static Vector2 GetDirection(int index) => Directions[index % Directions.Length];

        /// <summary>벽에서 margin만큼 떨어진 꼭짓점. 방 크기가 없으면 center 둘레를 방으로 친다.</summary>
        public static Vector2 GetPoint(Rect area, Vector2 center, float margin, int index)
        {
            if (area.width <= 0f || area.height <= 0f)
                area = new Rect(center - DefaultSize * 0.5f, DefaultSize);

            return area.center + GetDirection(index) * (area.size * 0.5f - Vector2.one * margin);
        }
    }
}
