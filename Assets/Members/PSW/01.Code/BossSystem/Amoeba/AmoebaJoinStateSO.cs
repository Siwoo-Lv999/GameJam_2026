using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    [CreateAssetMenu(fileName = "Amoeba join", menuName = "SO/Boss/Amoeba/Join state", order = 5)]
    public class AmoebaJoinStateSO : StateSO
    {
        [Tooltip("모이는 데 걸리는 시간. 짧을수록 빠르다")]
        public float joinTime = 0.3f;
        [Tooltip("합쳐질 때 출렁이는 정도")]
        public float squash = 0.15f;
        public float recoverTime = 0.4f;
    }
}
