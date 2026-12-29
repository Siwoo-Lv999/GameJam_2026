using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    [CreateAssetMenu(fileName = "Tupan shoot", menuName = "SO/Boss/Tupan/Shoot state", order = 4)]
    public class TupanShootStateSO : StateSO
    {
        [Tooltip("꼭짓점 세 곳을 도는 횟수")]
        [Min(1)] public int roundCount = 2;
        [Tooltip("한 발을 모으는 시간")]
        public float chargeTime = 0.4f;
        public float speed = 13f;
        public int damage = 1;
        public float recoverTime = 0.6f;
    }
}
