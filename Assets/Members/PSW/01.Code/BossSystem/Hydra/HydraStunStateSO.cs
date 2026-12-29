using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    [CreateAssetMenu(fileName = "Hydra stun", menuName = "SO/Boss/Hydra/Stun state", order = 5)]
    public class HydraStunStateSO : StateSO
    {
        [Tooltip("무너져서 움직이지 못하는 시간")]
        public float stunTime = 2f;
        [Tooltip("무너지는 순간 입에서 튀는 정도")]
        public float burstRadius = 1.4f;
    }
}
