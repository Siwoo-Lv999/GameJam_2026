using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    [CreateAssetMenu(fileName = "Tupan appear", menuName = "SO/Boss/Tupan/Appear state", order = 0)]
    public class TupanAppearStateSO : StateSO
    {
        [Tooltip("가운데 아메바가 녹으면서 커지는 시간")]
        public float meltTime = 1.6f;
        public float shake = 0.06f;
        [Tooltip("다 나온 뒤 첫 공격까지의 시간. 이 동안 아메바들이 모서리로 간다")]
        public float readyTime = 1.4f;
    }
}
