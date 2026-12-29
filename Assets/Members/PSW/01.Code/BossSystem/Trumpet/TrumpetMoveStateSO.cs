using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    [CreateAssetMenu(fileName = "Trumpet move", menuName = "SO/Boss/Trumpet/Move state", order = 5)]
    public class TrumpetMoveStateSO : StateSO
    {
        [Tooltip("떨어지기 전에 움츠리는 시간")]
        public float detachTime = 0.35f;
        public float swimStretch = 0.8f;
        [Tooltip("새 자리에 붙은 뒤 몸을 펴는 시간")]
        public float attachTime = 0.4f;
    }
}
