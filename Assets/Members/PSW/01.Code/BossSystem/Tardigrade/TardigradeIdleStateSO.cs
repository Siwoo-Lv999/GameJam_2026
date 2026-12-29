using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    [CreateAssetMenu(fileName = "Tardigrade idle", menuName = "SO/Boss/Tardigrade/Idle state", order = 0)]
    public class TardigradeIdleStateSO : StateSO
    {
        [Tooltip("공격과 공격 사이의 시간 (최소, 최대)")]
        public Vector2 idleTime = new(1f, 1.8f);
        [Tooltip("플레이어를 쫓아 걷는 속도")]
        public float walkSpeed = 3.2f;
        [Tooltip("플레이어와 이만큼 가까우면 멈춘다")]
        public float stopDistance = 3.5f;
    }
}
