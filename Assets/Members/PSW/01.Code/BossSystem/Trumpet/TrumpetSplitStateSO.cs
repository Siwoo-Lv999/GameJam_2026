using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    [CreateAssetMenu(fileName = "Trumpet split", menuName = "SO/Boss/Trumpet/Split state", order = 6)]
    public class TrumpetSplitStateSO : StateSO
    {
        [Tooltip("몸을 떨다가 나뉘기까지의 시간")]
        public float splitTime = 1f;
        public Color warningColor = new(1f, 0.5f, 0.6f);
        public float shakeAmount = 0.12f;
    }
}
