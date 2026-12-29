using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    [CreateAssetMenu(fileName = "Amoeba phase shift", menuName = "SO/Boss/Amoeba/PhaseShift state", order = 6)]
    public class AmoebaPhaseShiftStateSO : StateSO
    {
        [Tooltip("강제로 모이는 데 걸리는 시간. 짧을수록 빠르다")]
        public float joinTime = 0.25f;
        [Tooltip("모인 뒤 떠는 시간. 이 동안 가운데 아메바의 몸이 감싸인다")]
        public float shakeTime = 1.2f;
        public Color shakeColor = new(1f, 0.4f, 0.36f);
    }
}
