using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    [CreateAssetMenu(fileName = "Tardigrade charge", menuName = "SO/Boss/Tardigrade/Charge state", order = 1)]
    public class TardigradeChargeStateSO : StateSO
    {
        [Tooltip("몸을 낮추고 예고하는 시간")]
        public float readyTime = 0.75f;
        [Tooltip("내려찍기에서 바로 이어질 때 예고하는 시간")]
        public float comboReadyTime = 0.35f;
        public float speed = 18f;
        [Tooltip("이만큼 달리거나 벽에 부딪히면 멈춘다")]
        public float distance = 18f;
        public float recoverTime = 0.7f;
        [Tooltip("벽에 부딪혀 약점을 드러낸 채 비틀거리는 시간")]
        public float wallStunTime = 1.2f;
        public int damage = 1;
        [Tooltip("들이받은 플레이어를 날리는 속도 (앞, 위)")]
        public Vector2 knockback = new(14f, 10f);
        [Tooltip("몸이 부딪히는 범위")]
        public Vector2 hitSize = new(5.8f, 2.8f);
        public Color warningColor = new(1f, 0.55f, 0.45f);
    }
}
