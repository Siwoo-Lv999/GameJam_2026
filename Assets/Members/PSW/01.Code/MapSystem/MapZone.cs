using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>타일, 시드, 보스를 하나씩 가진 맵의 한 구역</summary>
    [Serializable]
    public class MapZone
    {
        public string name;
        public TileBase tile;
        public GameObject bossPrefab;
        [Tooltip("같은 숫자면 이 구역은 항상 같은 모양이 된다. 첫 구역이 바뀌면 다른 구역으로 들어가는 곳도 바뀐다")]
        public int seed;
        [Tooltip("켜면 맵 생성 버튼을 눌러도 시드를 바꾸지 않는다")]
        public bool lockSeed;
        [Tooltip("이 구역의 방이 놓일 수 있는 격자 범위. 첫 구역은 (0, 0) 칸이 입구다. 나머지는 첫 구역과 맞닿아야 한다")]
        public RectInt cells;
        [Tooltip("장식에 곱하는 색")]
        public Color decorationTint = Color.white;
        [Tooltip("덩굴에 곱하는 색. 타일보다 어둡게 둔다")]
        public Color vineColor = new(0.3f, 0.3f, 0.3f);
        [Tooltip("이어진 일반 방들의 바닥이 물에 잠길 확률")]
        [Range(0f, 1f)] public float waterChance;
        public Color waterColor = new(0.16f, 0.5f, 0.72f, 0.5f);
    }
}
