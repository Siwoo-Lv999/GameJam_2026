using System.Collections.Generic;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    public enum RoomType
    {
        Entrance, Normal, Rest, Boss, FinalBoss
    }

    /// <summary>방 하나. Cells는 맵 격자에서 차지하는 칸이다.</summary>
    public class MapRoom
    {
        public RoomType Type { get; }
        public RectInt Cells { get; }
        /// <summary>몇 번째 구역의 방인지</summary>
        public int Zone { get; }
        public List<MapLink> Links { get; } = new();
        /// <summary>양자 포탈도 있는 휴식방인지. 구역마다 하나씩 있다</summary>
        public bool HasPortal { get; set; }

        public bool IsBossRoom => Type is RoomType.Boss or RoomType.FinalBoss;

        public MapRoom(RoomType type, RectInt cells, int zone)
        {
            Zone = zone;
            Type = type;
            Cells = cells;
        }
    }

    /// <summary>두 방을 잇는 통로</summary>
    public class MapLink
    {
        public MapRoom A { get; }
        public MapRoom B { get; }
        public bool IsVertical { get; }
        /// <summary>세로 통로면 바닥이 뚫리는 위쪽 칸, 가로 통로면 왼쪽 벽이 뚫리는 오른쪽 칸</summary>
        public Vector2Int Cell { get; }

        public MapLink(MapRoom a, MapRoom b, bool isVertical, Vector2Int cell)
        {
            A = a;
            B = b;
            IsVertical = isVertical;
            Cell = cell;
        }
    }
}
