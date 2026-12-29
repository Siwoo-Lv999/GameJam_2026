using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    [CreateAssetMenu(fileName = "Tupan rest", menuName = "SO/Boss/Tupan/Rest state", order = 6)]
    public class TupanRestStateSO : StateSO
    {
        [Tooltip("공격하지 않고 쉬는 시간. 플레이어가 마음껏 때릴 수 있다")]
        public float restTime = 5.5f;
        [Tooltip("쉬는 동안 방 바닥에서 떨어진 높이")]
        public float height = 3f;
        [Tooltip("쉴 자리로 가는 속도")]
        public float moveSpeed = 12f;
    }
}
