using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    [CreateAssetMenu(fileName = "Trumpet stun", menuName = "SO/Boss/Trumpet/Stun state", order = 8)]
    public class TrumpetStunStateSO : StateSO
    {
        [Tooltip("무너져서 움직이지 못하는 시간. 다시 일어나는 시간까지 더한 값")]
        public float stunTime = 2f;
        [Tooltip("깨어나며 몸을 떠는 시간")]
        public float wakeTime = 0.4f;
        [Tooltip("주저앉은 몸의 길이. 1이 평소 길이")]
        public float stretch = 0.7f;
        public float shakeAmount = 0.06f;
        [Tooltip("무너지는 순간 입에서 튀는 정도. 가장 큰 몸 기준")]
        public float burstRadius = 1.6f;
    }
}
