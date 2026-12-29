using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    [CreateAssetMenu(fileName = "Tardigrade stomp", menuName = "SO/Boss/Tardigrade/Stomp state", order = 2)]
    public class TardigradeStompStateSO : StateSO
    {
        [Min(1)] public int count = 4;
        [Tooltip("앞발을 드는 시간")]
        public float raiseTime = 0.18f;
        [Tooltip("앞발을 들 때 몸 앞쪽이 들리는 각도")]
        public float raiseAngle = 14f;
        [Tooltip("내려찍은 뒤 다시 들기까지의 시간")]
        public float downTime = 0.12f;
        [Tooltip("발을 드는 동안 플레이어 쪽으로 다가가는 속도")]
        public float walkSpeed = 4f;
        [Tooltip("이어서 돌진할 상대가 없을 때만 쉰다")]
        public float recoverTime = 0.6f;
        public Color warningColor = new(1f, 0.75f, 0.45f);
    }
}
