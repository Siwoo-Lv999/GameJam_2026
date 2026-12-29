using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    [CreateAssetMenu(fileName = "Trumpet roar", menuName = "SO/Boss/Trumpet/Roar state", order = 2)]
    public class TrumpetRoarStateSO : StateSO
    {
        [Header("예고")]
        public float warningTime = 0.55f;
        public Color warningColor = new(1f, 0.9f, 0.3f);
        [Tooltip("포효 직전 이 시간 동안은 조준을 멈춘다")]
        public float aimLockTime = 0.2f;

        [Header("포효")]
        public float roarTime = 0.5f;
        public int damage = 2;

        [Header("지침")]
        [Tooltip("어지러워하는 시간. 플레이어의 공격 기회")]
        public float tiredTime = 1.6f;
        [Tooltip("그중 입을 다무는 시간")]
        public float closeTime = 0.25f;
    }
}
