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
        [Tooltip("뿜는 동안 쫓아가는 속도 배율. 1이면 평소 추적 속도")]
        public float breathSpeed = 1f;
        [Tooltip("이 거리부터 속도를 줄이기 시작한다")]
        public float slowDistance = 3.5f;
        [Tooltip("이 거리에서 멈춘다. 플레이어를 지나치지 않고 불을 계속 맞히기 위함")]
        public float stopDistance = 1.5f;
        [Tooltip("뿜는 동안 플레이어를 따라 도는 정도. 높을수록 피하기 어렵다")]
        public float breathTurn = 0.8f;
        public int damage = 1;
        public float damageInterval = 0.3f;

        [Header("후딜")]
        public float recoverTime = 0.6f;
        public float recoverSpeed = 0.3f;

        [Header("연계")]
        [Tooltip("끝난 직후 후딜 없이 바로 돌진할 확률")]
        [Range(0f, 1f)] public float chargeChance = 0.5f;
    }
}
