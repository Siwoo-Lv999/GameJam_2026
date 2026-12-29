using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    [CreateAssetMenu(fileName = "Trumpet suction", menuName = "SO/Boss/Trumpet/Suction state", order = 1)]
    public class TrumpetSuctionStateSO : StateSO
    {
        [Header("예고")]
        public float warningTime = 0.7f;
        public Color warningColor = new(0.5f, 0.9f, 1f);

        [Header("흡입")]
        public float suctionTime = 2.4f;
        [Tooltip("빨아들이는 동안 플레이어를 따라 도는 정도")]
        public float suctionTurn = 0.25f;
        [Tooltip("입에 닿았을 때 데미지")]
        public int biteDamage = 5;
        public float spitOutSpeed = 16f;

        [Header("마무리")]
        [Tooltip("입을 다무는 시간. 끝나면 바로 포효한다")]
        public float closeTime = 0.25f;
    }
}
