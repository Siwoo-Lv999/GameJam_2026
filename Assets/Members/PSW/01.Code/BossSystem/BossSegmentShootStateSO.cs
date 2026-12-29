using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    [CreateAssetMenu(fileName = "Boss segment shoot", menuName = "SO/Boss/Segment shoot state", order = 4)]
    public class BossSegmentShootStateSO : StateSO
    {
        [Header("예고")]
        public float warningTime = 0.6f;
        public Color warningColor = new(1f, 0.4f, 0.3f);

        [Header("발사")]
        [Tooltip("앞 마디가 쏜 뒤 다음 마디가 쏠 때까지의 시간. 0이면 한꺼번에 쏜다")]
        [Min(0f)] public float segmentInterval = 0.07f;
        public float projectileSpeed = 8f;
        public int damage = 1;

        [Header("이동")]
        [Tooltip("예고와 발사 중 이동 속도 배율. 1이면 평소 추적 속도")]
        public float moveSpeed = 0.8f;
        [Tooltip("플레이어가 이 거리보다 가까우면 방향을 틀지 않고 그대로 지나간다")]
        public float passDistance = 3f;

        [Header("후딜")]
        public float recoverTime = 0.5f;

        [Header("연계")]
        [Tooltip("끝난 직후 후딜 없이 바로 돌진할 확률")]
        [Range(0f, 1f)] public float chargeChance = 0.5f;
    }
}
