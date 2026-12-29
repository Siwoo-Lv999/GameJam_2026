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

        [Header("Shoot")]
        [Tooltip("뒤집혀 떨어지는 순간 사방으로 쏘는 투사체 수")]
        public int shootCount = 12;
        public float shootSpeed = 9f;
        public int shootDamage = 1;
        [Tooltip("튀어 오른 동안 깜빡이며 발사를 예고하는 색")]
        public Color shootWarningColor = new(1f, 0.45f, 0.4f);

        [Header("Inflate")]
        [Tooltip("서서히 부풀며 피해를 덜 받는 시간")]
        public float inflateTime = 3f;
        public float inflateScale = 1.25f;
        [Tooltip("크게 부풀어 플레이어를 밀어내는 시간")]
        public float burstTime = 0.35f;
        public float burstScale = 1.55f;
        public float pushRadius = 7f;
        [Tooltip("밀어내는 속도 (옆, 위). 옆 속도는 벽에 닿을 때까지 줄지 않는다")]
        public Vector2 pushSpeed = new(32f, 14f);
        [Tooltip("밀어낸 직후 사방으로 쏘는 투사체 수")]
        public int burstShootCount = 16;
        public float burstShootSpeed = 11f;
        public int burstShootDamage = 1;
        [Tooltip("다시 일어나는 시간")]
        public float riseTime = 0.6f;
        public Color warningColor = new(0.75f, 1f, 0.6f);
    }
}
