using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    [CreateAssetMenu(fileName = "Boss shoot", menuName = "SO/Boss/Shoot state", order = 3)]
    public class BossShootStateSO : StateSO
    {
        [Header("예고")]
        public float warningTime = 0.6f;
        public Color warningColor = new(0.4f, 1f, 0.2f);

        [Header("발사")]
        [Tooltip("연속으로 쏘는 횟수")]
        [Min(1)] public int volleyCount = 3;
        public float volleyInterval = 0.45f;
        [Tooltip("한 번에 뱉는 방울 수")]
        [Min(1)] public int projectileCount = 3;
        public float spreadAngle = 40f;
        public float projectileSpeed = 12f;
        public int damage = 1;

        [Header("이동")]
        [Tooltip("예고와 발사 중 이동 속도 배율")]
        public float aimSpeed = 0.2f;
        [Tooltip("예고와 발사 중 플레이어를 따라 도는 정도")]
        public float aimTurn = 2.5f;

        [Header("후딜")]
        public float recoverTime = 0.6f;

        [Header("연계")]
        [Tooltip("끝난 직후 후딜 없이 바로 돌진할 확률")]
        [Range(0f, 1f)] public float chargeChance = 0.5f;
    }
}
