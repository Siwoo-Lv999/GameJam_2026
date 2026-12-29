using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    [CreateAssetMenu(fileName = "Amoeba rush", menuName = "SO/Boss/Amoeba/Rush state", order = 7)]
    public class AmoebaRushStateSO : StateSO
    {
        [Tooltip("아메바 하나가 돌진하는 횟수")]
        [Min(1)] public int countPerPetal = 1;
        [Tooltip("앞 아메바의 돌진이 끝나고 다음 아메바가 준비하기까지의 시간")]
        public float interval = 0.15f;
        [Tooltip("뒤로 물러나며 예고하는 시간. 끝날 때 플레이어가 있던 쪽으로 돌진한다")]
        public float readyTime = 0.5f;
        [Tooltip("예고하며 물러나는 거리")]
        public float backDistance = 0.9f;
        [Tooltip("플레이어 달리기는 8.5")]
        [Min(1f)] public float speed = 24f;
        [Tooltip("플레이어를 지나 더 나아가는 거리")]
        public float overshoot = 3f;
        public int damage = 1;
        [Tooltip("돌진한 뒤 제자리로 돌아가는 데 걸리는 시간. 짧을수록 빠르다")]
        public float returnTime = 0.3f;
        public float recoverTime = 0.6f;
        public Color warningColor = new(1f, 0.45f, 0.4f);
    }
}
