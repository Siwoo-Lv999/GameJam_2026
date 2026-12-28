using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    [CreateAssetMenu(fileName = "Boss breath", menuName = "SO/Boss/Breath state", order = 1)]
    public class BossBreathStateSO : StateSO
    {
        [Header("예고")]
        public float warningTime = 0.6f;
        public float warningSpeed = 0.15f;
        public float warningTurn = 2.5f;
        public Color warningColor = new(0.4f, 1f, 0.2f);

        [Header("불 뿜기")]
        public float breathTime = 1.8f;
        public float breathSpeed = 0.35f;
        [Tooltip("뿜는 동안 플레이어를 따라 도는 정도. 높을수록 피하기 어렵다")]
        public float breathTurn = 0.4f;
        public int damage = 1;
        public float damageInterval = 0.3f;

        [Header("후딜")]
        public float recoverTime = 0.6f;
        public float recoverSpeed = 0.3f;
    }
}
