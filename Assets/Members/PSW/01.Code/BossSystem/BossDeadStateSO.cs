using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    [CreateAssetMenu(fileName = "Boss dead", menuName = "SO/Boss/Dead state", order = 3)]
    public class BossDeadStateSO : StateSO
    {
        [Tooltip("죽은 뒤 온몸이 터질 때까지의 시간")]
        public float stopTime = 0.6f;
    }
}
