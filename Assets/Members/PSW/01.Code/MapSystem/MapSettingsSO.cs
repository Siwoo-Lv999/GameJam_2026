using Members.PSW._01.Code.BossSystem;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>개수 범위는 모두 x 이상 y 이하</summary>
    [CreateAssetMenu(fileName = "MapSettings", menuName = "SO/Map/Settings", order = 0)]
    public class MapSettingsSO : ScriptableObject
    {
        [Header("Rooms")]
        [Tooltip("구역 하나의 방 수. 보스방과 휴식방도 센다")]
        public Vector2Int roomsPerZone = new(16, 20);
        [Tooltip("구역 입구에서 보스 앞 휴식방까지의 일반 방 수. 남는 방은 곁길이 된다")]
        public Vector2Int mainPathRooms = new(7, 9);
        [Tooltip("맞닿은 일반 방끼리 지름길을 뚫을 확률")]
        [Range(0f, 1f)] public float loopChance = 0.3f;

        [Header("Size (격자 칸)")]
        public Vector2Int bossRoomSize = new(2, 1);
        public Vector2Int finalBossRoomSize = new(3, 1);
        [Range(0f, 1f)] public float bigRoomChance = 0.35f;

        [Header("Enemy")]
        [Tooltip("일반 방 한 칸에 나오는 적 수")]
        public Vector2Int enemiesPerCell = new(1, 2);
        [Tooltip("뽑은 적을 실제로 놓을 확률. 0.4면 전체 적 수가 평균 40%가 된다")]
        [Range(0f, 1f)] public float enemySpawnRate = 0.4f;
        [Tooltip("적 하나를 뽑을 때 구역의 비행 적이 나올 확률")]
        [Range(0f, 1f)] public float flyingChance = 1f / 6f;
        [Tooltip("같은 칸에 나오는 적끼리 떨어지는 최소 거리")]
        [Min(0f)] public float enemySpacing = 3f;
        [Tooltip("비행 적의 발이 바닥에서 떨어지는 높이")]
        [Min(0f)] public float flyingHeight = 1.15f;

        [Header("Difficulty")]
        [Tooltip("보스를 하나 잡을 때마다 적의 체력이 늘어나는 비율. 0.08이면 네 마리를 잡았을 때 1.32배다")]
        [Range(0f, 0.3f)] public float enemyHealthPerBoss = 0.08f;
        [Tooltip("보스를 하나 잡을 때마다 남은 보스의 체력이 늘어나는 비율. 최종 보스도 늘어난다")]
        [Range(0f, 0.3f)] public float bossHealthPerBoss = 0.06f;

        [Header("Boss")]
        [Tooltip("보스가 나올 때 보여 주는 연출. 비워두면 연출 없이 바로 싸운다")]
        public BossIntro bossIntroPrefab;

        [Header("Final boss")]
        [Tooltip("최종 보스방 가운데에 놓는다. 구슬이 모두 모이면 여기서 보스를 부른다")]
        public OrbAltar altarPrefab;
    }
}
