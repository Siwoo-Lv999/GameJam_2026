using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    [CreateAssetMenu(fileName = "Trumpet spit", menuName = "SO/Boss/Trumpet/Spit state", order = 4)]
    public class TrumpetSpitStateSO : StateSO
    {
        [Header("예고")]
        public float warningTime = 0.6f;
        public Color warningColor = new(0.4f, 1f, 0.2f);

        [Header("뱉기")]
        [Min(1)] public int volleyCount = 2;
        public float volleyInterval = 0.6f;
        [Min(1)] public int projectileCount = 5;
        [Tooltip("떨어지는 자리 사이의 간격")]
        public float spacing = 2.6f;
        public float gravity = 20f;
        [Tooltip("거리에 따라 정해지는 날아가는 시간 (최소, 최대)")]
        public Vector2 flightTime = new(0.8f, 1.5f);
        public int damage = 1;

        [Header("투사체 분열")]
        [Tooltip("날아가는 도중에 나뉘는 수. 1이면 나뉘지 않는다")]
        [Min(1)] public int splitCount = 1;
        [Tooltip("나뉜 방울이 떨어지는 자리 사이의 간격")]
        public float splitSpacing = 2.3f;

        [Header("후딜")]
        public float recoverTime = 0.5f;
    }
}
