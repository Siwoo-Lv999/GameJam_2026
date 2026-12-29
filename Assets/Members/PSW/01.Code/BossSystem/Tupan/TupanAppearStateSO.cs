using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    [CreateAssetMenu(fileName = "Tupan appear", menuName = "SO/Boss/Tupan/Appear state", order = 0)]
    public class TupanAppearStateSO : StateSO
    {
        [Tooltip("감싸인 가운데 아메바가 풀리며 모습이 드러나는 시간")]
        public float meltTime = 1f;
        [Tooltip("드러난 뒤 꼬리가 나오는 시간")]
        public float tailTime = 0.6f;
        [Tooltip("다 나온 뒤 첫 공격까지의 시간. 이 동안 아메바들이 모서리로 간다")]
        public float readyTime = 1.4f;
    }
}
