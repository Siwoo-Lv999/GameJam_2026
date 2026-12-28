using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    [CreateAssetMenu(fileName = "Boss summon", menuName = "SO/Boss/Summon state", order = 2)]
    public class BossSummonStateSO : StateSO
    {
        [Header("예고")]
        public float warningTime = 0.7f;
        public float warningSpeed = 0.3f;
        public Color warningColor = new(1f, 0.85f, 0.2f);

        [Header("생성")]
        [Min(1)] public int summonCount = 3;
        [Tooltip("한 마리씩 나오는 간격")]
        public float summonInterval = 0.3f;
        public float summonSpeed = 0.5f;

        [Header("후딜")]
        public float recoverTime = 0.5f;
    }
}
