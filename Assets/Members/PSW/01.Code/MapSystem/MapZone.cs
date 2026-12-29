using System;
using _LumenLib.PoolingSystem.Runtime;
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
        [Tooltip("일반 방에 나오는 적. 같은 확률로 하나씩 뽑고, 비우면 나오지 않는다. PoolManager에도 있어야 한다")]
        public PoolingObjectDataSO[] enemies;
        [Tooltip("가끔 enemies 대신 공중에 떠서 나오는 강한 적. 비우면 나오지 않는다. PoolManager에도 있어야 한다")]
        public PoolingObjectDataSO[] flyingElites;
        [Tooltip("보스방 입구를 막는 봉인. 비우면 처음부터 열려 있다. 첫 구역에는 쓰지 않는다")]
        public BossSeal sealPrefab;
        [Tooltip("봉인을 푸는 목표. 구역 곳곳에 흩어 놓는다")]
        public SealTarget sealTargetPrefab;
        [Tooltip("목표마다 옆방에 하나씩 놓는 물건. 비우면 놓지 않는다")]
        public GameObject sealHelperPrefab;
        [Tooltip("같은 숫자면 이 구역은 항상 같은 모양이 된다. 들어오는 구역이 바뀌면 이 구역의 입구도 바뀐다")]
        public int seed;
        [Tooltip("켜면 맵 생성 버튼을 눌러도 시드를 바꾸지 않는다")]
        public bool lockSeed;
        [Tooltip("이 구역의 방이 놓일 수 있는 격자 범위. 첫 구역은 (0, 0) 칸이 입구다. 나머지는 들어오는 구역과 맞닿아야 한다")]
        public RectInt cells;
        [Tooltip("몇 번째 구역에서 들어오는지. 첫 구역이 0이고, 자기보다 앞에 있는 구역만 고를 수 있다")]
        [Min(0)] public int entryZone;
        [Tooltip("장식에 곱하는 색")]
        public Color decorationTint = Color.white;
        [Tooltip("덩굴에 곱하는 색. 타일보다 어둡게 둔다")]
        public Color vineColor = new(0.3f, 0.3f, 0.3f);
        [Tooltip("동굴 배경색. 배경 실루엣은 이 색을 밝거나 어둡게 해서 쓴다")]
        public Color backdropColor = new(0.35f, 0.2f, 0.22f);
        [Tooltip("이 구역에 있을 때의 전역광 색. 타일과 캐릭터까지 물든다")]
        public Color lightColor = new(0.72f, 0.62f, 0.9f);
        [Tooltip("빛나는 버섯과 그 둘레를 비추는 색")]
        public Color glowColor = new(0.8f, 0.5f, 1f);
        [Tooltip("이어진 일반 방들의 바닥이 물에 잠길 확률")]
        [Range(0f, 1f)] public float waterChance;
        public Color waterColor = new(0.16f, 0.5f, 0.72f, 0.5f);
    }
}
