using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>비슷한 자리에 놓이는 장식 묶음. 스프라이트의 피벗이 땅 표면에 닿는다.</summary>
    [Serializable]
    public class DecorationGroup
    {
        public string name;
        public Sprite[] sprites;
        public bool onCeiling;
        [Tooltip("켜면 땅 앞에 그려 바닥 선을 가린다. 적과 플레이어보다는 항상 뒤에 있다")]
        public bool inFront;
        [Tooltip("놓을 수 있는 자리마다 실제로 놓을 확률")]
        [Range(0f, 1f)] public float chance = 0.3f;
        [Tooltip("같은 묶음끼리 벌리는 최소 칸 수")]
        [Min(1)] public int spacing = 3;
        [Tooltip("가운데에서 양옆으로 평평해야 하는 칸 수")]
        [Min(0)] public int halfWidth = 1;
        [Tooltip("비어 있어야 하는 높이 (칸)")]
        [Min(1)] public int space = 2;
        public Vector2 scale = new(0.8f, 1.2f);
        [Tooltip("휴식 지점 둘레는 비운다")]
        public bool avoidRest;
    }

    /// <summary>지하 장식과 벽 안쪽 어둠</summary>
    [CreateAssetMenu(fileName = "MapDecoration", menuName = "SO/Map/Decoration", order = 1)]
    public class MapDecorationSO : ScriptableObject
    {
        public DecorationGroup[] groups;
        [Tooltip("지상의 나무, 풀, 돌. 앞에 있는 묶음이 먼저 자리를 잡고, 땅 뒤에 그리는 묶음끼리는 겹치지 않는다")]
        public DecorationGroup[] surfaceGroups;

        [Header("Glow")]
        [Tooltip("스스로 빛나는 장식. spacing은 위아래까지 따진 거리다. 색은 구역에서 정한다")]
        public DecorationGroup glow;
        [Tooltip("조명을 받지 않는 재질")]
        public Material glowMaterial;
        [Tooltip("장식마다 하나씩 붙는 조명")]
        public Light2D glowLight;

        [Header("Wall shade")]
        [Tooltip("벽 안쪽을 덮는 색. 알파가 가장 깊은 곳의 진하기다")]
        public Color shadeColor = new(0.03f, 0.015f, 0.04f, 0.92f);
        [Tooltip("표면에서 이만큼 들어간 곳부터 어두워진다 (칸)")]
        [Min(0f)] public float shadeStart = 1f;
        [Tooltip("가장 어두워질 때까지의 깊이 (칸)")]
        [Min(0.1f)] public float shadeLength = 5f;

        [Header("Vine")]
        [Tooltip("가로로 이어지는 덩굴 그림을 쓰는 재질. 색은 구역에서 정한다")]
        public Material vineMaterial;
        [Tooltip("덩굴 하나가 차지하는 빈 공간 (칸). 작을수록 많아진다")]
        [Min(10f)] public float vineArea = 70f;
        [Tooltip("양 끝 사이의 가로 거리 (칸)")]
        public Vector2 vineSpan = new(5f, 14f);
        [Tooltip("가로 거리에 견준 늘어지는 깊이")]
        public Vector2 vineSag = new(0.15f, 0.35f);
        [Tooltip("잎까지 포함한 그림의 높이 (칸)")]
        public Vector2 vineWidth = new(0.75f, 1.05f);

        [Header("Water")]
        [Tooltip("메시를 그릴 수 있는 셰이더(PSW/2D/Water)를 써야 한다. 색은 구역에서 정한다")]
        public Material waterMaterial;
        [Tooltip("플레이어가 물에 떨어질 때 튀는 물방울. 개수와 속도는 MapWater가 정한다")]
        public ParticleSystem waterSplash;
        [Tooltip("수면을 따라 깔리는 Freeform 조명. 모양과 색은 MapWater가 정한다")]
        public Light2D waterLight;
    }
}
