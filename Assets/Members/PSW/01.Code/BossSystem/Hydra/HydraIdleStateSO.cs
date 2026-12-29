using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    [CreateAssetMenu(fileName = "Hydra idle", menuName = "SO/Boss/Hydra/Idle state", order = 0)]
    public class HydraIdleStateSO : StateSO
    {
        [Tooltip("공격과 공격 사이의 시간 (최소, 최대)")]
        public Vector2 idleTime = new(0.8f, 1.4f);
    }
}
