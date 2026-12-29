using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    [CreateAssetMenu(fileName = "Hydra block", menuName = "SO/Boss/Hydra/Block state", order = 3)]
    public class HydraBlockStateSO : StateSO
    {
        [Header("봉쇄")]
        [Tooltip("플레이어 양옆으로 이만큼 떨어진 곳에 촉수를 박는다")]
        public float gap = 7.5f;
        public TentacleStab block = new() { aimTime = 0.25f, lockTime = 0.15f, holdTime = 3.7f, overshoot = 4f };

        [Header("추가 공격")]
        [Tooltip("봉쇄를 시작한 뒤 추가 공격까지의 시간")]
        public float attackDelay = 0.6f;
        [Min(0)] public int attackCount = 8;
        public float attackInterval = 0.36f;
        public TentacleStab attack = new() { aimTime = 0.14f, lockTime = 0.08f, holdTime = 0.12f };

        [Header("후딜")]
        public float recoverTime = 0.5f;
    }
}
