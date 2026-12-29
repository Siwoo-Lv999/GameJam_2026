using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    [CreateAssetMenu(fileName = "Tardigrade flip", menuName = "SO/Boss/Tardigrade/Flip state", order = 5)]
    public class TardigradeFlipStateSO : StateSO
    {
        [Tooltip("튀어 오르는 속도")]
        public float popSpeed = 11f;
        [Tooltip("뒤집히는 데 걸리는 시간")]
        public float tumbleTime = 0.5f;
        [Tooltip("무방비로 버둥거리는 시간")]
        public float openTime = 4f;

        [Header("Inflate")]
        [Tooltip("서서히 부풀며 피해를 덜 받는 시간")]
        public float inflateTime = 3f;
        public float inflateScale = 1.25f;
        [Tooltip("크게 부풀어 플레이어를 밀어내는 시간")]
        public float burstTime = 0.35f;
        public float burstScale = 1.55f;
        public float pushRadius = 7f;
        [Tooltip("밀어내는 속도 (옆, 위)")]
        public Vector2 pushSpeed = new(18f, 10f);
        [Tooltip("다시 일어나는 시간")]
        public float riseTime = 0.6f;
        public Color warningColor = new(0.75f, 1f, 0.6f);
    }
}
