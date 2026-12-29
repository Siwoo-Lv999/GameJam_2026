using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    [CreateAssetMenu(fileName = "Hydra stab", menuName = "SO/Boss/Hydra/Stab state", order = 1)]
    public class HydraStabStateSO : StateSO
    {
        [Tooltip("연속으로 찌르는 횟수")]
        [Min(1)] public int count = 5;
        [Tooltip("다음 촉수가 조준을 시작하기까지의 시간")]
        public float interval = 0.35f;
        public TentacleStab stab = new();
        public float recoverTime = 0.5f;
    }
}
