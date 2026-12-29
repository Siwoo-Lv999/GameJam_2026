using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    [CreateAssetMenu(fileName = "Boss charge", menuName = "SO/Boss/Charge state", order = 0)]
    public class BossChargeStateSO : StateSO
    {
        [Header("예고")]
        public float warningTime = 0.7f;
        [Tooltip("돌진 직전 이 시간 동안은 조준을 멈춘다. 길수록 피하기 쉽다")]
        public float aimLockTime = 0.15f;
        public float warningSpeed = 0.15f;
        public float warningTurn = 2.5f;

        [Header("돌진")]
        public float chargeTime = 0.45f;
        public float chargeSpeed = 4f;
        public int damage = 1;

        [Header("남는 불")]
        [Tooltip("돌진한 자리에 남는 불. 비워두면 남기지 않는다")]
        public FireTrail firePrefab;
        public int fireDamage = 1;

        [Header("후딜")]
        public float recoverTime = 0.6f;
        public float recoverSpeed = 0.3f;
    }
}
