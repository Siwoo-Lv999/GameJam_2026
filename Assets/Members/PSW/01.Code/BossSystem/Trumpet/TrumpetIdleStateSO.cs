using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    [CreateAssetMenu(fileName = "Trumpet idle", menuName = "SO/Boss/Trumpet/Idle state", order = 0)]
    public class TrumpetIdleStateSO : StateSO
    {
        [Tooltip("공격과 공격 사이의 시간 (최소, 최대)")]
        public Vector2 idleTime = new(0.7f, 1.3f);
        [Tooltip("공격한 뒤 다음 공격 대신 자리를 옮길 확률. 옮긴 뒤에는 반드시 공격한다")]
        [Range(0f, 1f)] public float moveChance = 0.65f;
    }
}
