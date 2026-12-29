using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    [CreateAssetMenu(fileName = "Hydra block", menuName = "SO/Boss/Hydra/Block state", order = 3)]
    public class HydraBlockStateSO : StateSO
    {
        [Header("봉쇄")]
        [Tooltip("플레이어 양옆으로 이만큼 떨어진 곳에 촉수를 박는다")]
        public float gap = 3.5f;
        public TentacleStab block = new() { aimTime = 0.6f, lockTime = 0.25f, holdTime = 5.1f, overshoot = 4f };

        [Header("추가 공격")]
        [Tooltip("봉쇄를 시작한 뒤 추가 공격까지의 시간")]
        public float attackDelay = 1.1f;
        [Min(0)] public int attackCount = 5;
        public float attackInterval = 0.7f;
        public TentacleStab attack = new();

        [Header("후딜")]
        public float recoverTime = 0.5f;
    }
}
