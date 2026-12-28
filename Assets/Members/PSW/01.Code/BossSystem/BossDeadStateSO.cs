using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    [CreateAssetMenu(fileName = "Boss dead", menuName = "SO/Boss/Dead state", order = 3)]
    public class BossDeadStateSO : StateSO
    {
        [Tooltip("죽은 뒤 그대로 멈춰 있는 시간")]
        public float stopTime = 0.6f;
        [Tooltip("꼬리부터 머리까지 전부 사라지는 데 걸리는 시간")]
        public float vanishTime = 1f;
    }
}
