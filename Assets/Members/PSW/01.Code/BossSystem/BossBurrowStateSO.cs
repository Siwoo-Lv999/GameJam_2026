using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    [CreateAssetMenu(fileName = "Boss burrow", menuName = "SO/Boss/Burrow state", order = 9)]
    public class BossBurrowStateSO : StateSO
    {
        [Header("파고들기")]
        public float diveSpeed = 2.4f;
        public float diveTurn = 3f;

        [Header("예고")]
        [Tooltip("몸이 다 들어간 뒤 나올 자리에서 돌이 떨어지기 시작할 때까지의 시간")]
        public float hiddenTime = 0.35f;
        [Tooltip("나올 자리에서 돌이 떨어지는 시간")]
        public float warningTime = 1f;
        [Tooltip("튀어나오기 직전 이 시간 동안은 자리를 바꾸지 않는다. 길수록 피하기 쉽다")]
        public float aimLockTime = 0.45f;
        [Tooltip("벽이 플레이어에게서 이보다 멀면 그 벽으로는 나오지 않는다")]
        public float maxWallDistance = 17f;
        [Tooltip("플레이어 바로 앞에서 벗어나 비스듬히 나오는 정도. 0이면 항상 똑바로 나온다")]
        [Range(0f, 1f)] public float slant = 0.5f;

        [Header("돌진")]
        public float chargeSpeed = 3.2f;
        [Tooltip("플레이어가 있던 자리를 지나 더 나아가는 거리")]
        public float overshoot = 3f;
        public int damage = 1;

        [Header("후딜")]
        public float recoverTime = 0.5f;
        public float recoverSpeed = 0.3f;
    }
}
