using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    [CreateAssetMenu(fileName = "Amoeba idle", menuName = "SO/Boss/Amoeba/Idle state", order = 0)]
    public class AmoebaIdleStateSO : StateSO
    {
        [Tooltip("공격과 공격 사이의 시간 (최소, 최대)")]
        public Vector2 idleTime = new(0.7f, 1.2f);
        [Tooltip("결합한 채로 이만큼 공격하면 분리한다")]
        [Min(1)] public int joinedAttackCount = 2;
        [Tooltip("분리한 채로 이만큼 공격하면 다시 결합한다")]
        [Min(1)] public int splitAttackCount = 4;
    }
}
