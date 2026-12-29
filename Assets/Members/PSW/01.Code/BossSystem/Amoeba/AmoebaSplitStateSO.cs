using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    [CreateAssetMenu(fileName = "Amoeba split", menuName = "SO/Boss/Amoeba/Split state", order = 2)]
    public class AmoebaSplitStateSO : StateSO
    {
        [Tooltip("움츠리며 예고하는 시간")]
        public float readyTime = 0.7f;
        [Tooltip("움츠리는 정도. 1이면 움츠리지 않는다")]
        [Range(0.3f, 1f)] public float readyScale = 0.65f;
        [Tooltip("튀어나가는 데 걸리는 시간. 짧을수록 빠르다")]
        public float splitTime = 0.12f;
        [Tooltip("튀어나가는 동안 몸에 닿으면 맞는 시간")]
        public float hitTime = 0.4f;
        public int damage = 1;
        [Tooltip("다 튀어나간 뒤 돌진을 시작하기까지의 시간")]
        public float recoverTime = 0.5f;
        public Color warningColor = new(1f, 0.45f, 0.4f);
    }
}
