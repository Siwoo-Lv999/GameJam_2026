using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>개수 범위는 모두 x 이상 y 이하</summary>
    [CreateAssetMenu(fileName = "MapSettings", menuName = "SO/Map/Settings", order = 0)]
    public class MapSettingsSO : ScriptableObject
    {
        [Header("Main path")]
        [Tooltip("최종 보스방을 뺀 보스방 수")]
        [Min(1)] public int bossCount = 3;
        [Tooltip("보스 갈림길 사이마다 놓이는 일반 방 수")]
        public Vector2Int trunkRooms = new(2, 3);
        [Tooltip("갈림길에서 보스 앞 휴식방까지의 일반 방 수")]
        public Vector2Int branchRooms = new(1, 2);

        [Header("Extra")]
        [Tooltip("막다른 길로 덧붙이는 일반 방 수")]
        public Vector2Int extraRooms = new(3, 5);
        [Tooltip("맞닿은 일반 방끼리 지름길을 뚫을 확률")]
        [Range(0f, 1f)] public float loopChance = 0.3f;

        [Header("Size (격자 칸)")]
        public Vector2Int bossRoomSize = new(2, 1);
        public Vector2Int finalBossRoomSize = new(3, 1);
        [Range(0f, 1f)] public float bigRoomChance = 0.35f;
        [Tooltip("시작 지점에서 좌우로 뻗을 수 있는 칸 수")]
        [Min(3)] public int maxHalfWidth = 5;

        [Header("Enemy")]
        [Tooltip("일반 방 한 칸에 나오는 적 수")]
        public Vector2Int enemiesPerCell = new(1, 2);
    }
}
