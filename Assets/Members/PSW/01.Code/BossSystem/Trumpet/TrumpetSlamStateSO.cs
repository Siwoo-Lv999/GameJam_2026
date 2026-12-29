using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    [CreateAssetMenu(fileName = "Trumpet slam", menuName = "SO/Boss/Trumpet/Slam state", order = 3)]
    public class TrumpetSlamStateSO : StateSO
    {
        [Header("움츠리기")]
        public float warningTime = 0.65f;
        public Color warningColor = new(1f, 0.35f, 0.35f);
        public float crouchStretch = 0.75f;
        [Tooltip("내려찍기 직전 이 시간 동안은 조준을 멈춘다")]
        public float aimLockTime = 0.15f;

        [Header("내려찍기")]
        [Tooltip("최대로 뻗는 길이 배율")]
        public float maxStretch = 1.8f;
        public float strikeSpeed = 14f;
        public float strikeTime = 0.3f;
        public int damage = 3;
        public float knockbackSpeed = 12f;

        [Header("후딜")]
        public float recoverTime = 0.7f;
    }
}
