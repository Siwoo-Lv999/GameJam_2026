using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    [CreateAssetMenu(fileName = "Tupan idle", menuName = "SO/Boss/Tupan/Idle state", order = 1)]
    public class TupanIdleStateSO : StateSO
    {
        [Tooltip("공격과 공격 사이의 시간 (최소, 최대)")]
        public Vector2 idleTime = new(0.8f, 1.4f);
        [Tooltip("모서리의 아메바를 찌르고 나서 다음 아메바를 찌르기까지의 시간")]
        public float infectInterval = 11f;
    }
}
