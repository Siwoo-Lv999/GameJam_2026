using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    [CreateAssetMenu(fileName = "Boss stun", menuName = "SO/Boss/Stun state", order = 8)]
    public class BossStunStateSO : StateSO
    {
        [Tooltip("바닥에 떨어진 뒤 움직이지 못하는 시간")]
        public float stunTime = 2f;
    }
}
