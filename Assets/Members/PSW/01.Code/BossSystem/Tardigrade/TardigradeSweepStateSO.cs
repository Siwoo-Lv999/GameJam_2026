using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    [CreateAssetMenu(fileName = "Tardigrade sweep", menuName = "SO/Boss/Tardigrade/Sweep state", order = 4)]
    public class TardigradeSweepStateSO : StateSO
    {
        [Tooltip("앞발을 휘두르기 전 예고 시간")]
        public float frontReadyTime = 0.5f;
        [Tooltip("이어서 뒷발을 휘두르기 전 예고 시간")]
        public float backReadyTime = 0.35f;
        public float swingTime = 0.22f;
        public float recoverTime = 0.6f;
        public int damage = 1;
        [Tooltip("몸 한가운데에서 앞이나 뒤로 떨어진 공격 범위의 중심")]
        public float hitOffset = 3.2f;
        public Vector2 hitSize = new(3f, 3f);
        [Tooltip("휘두를 때 다리가 늘어나는 배율")]
        public float legStretch = 1.7f;
        public Vector2 knockback = new(12f, 8f);
        public Color warningColor = new(1f, 0.75f, 0.45f);
    }
}
