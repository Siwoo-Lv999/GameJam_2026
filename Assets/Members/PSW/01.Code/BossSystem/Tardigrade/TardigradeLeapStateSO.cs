using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    [CreateAssetMenu(fileName = "Tardigrade leap", menuName = "SO/Boss/Tardigrade/Leap state", order = 3)]
    public class TardigradeLeapStateSO : StateSO
    {
        [Tooltip("떨어질 자리를 조준하는 시간")]
        public float aimTime = 0.8f;
        [Tooltip("공중에 떠 있는 시간. 길수록 높이 뛴다")]
        public float airTime = 1.2f;
        [Tooltip("착지한 뒤 약점을 드러낸 채 쉬는 시간")]
        public float recoverTime = 0.9f;
        public int damage = 1;
        [Tooltip("착지할 때 맞는 범위")]
        public Vector2 hitSize = new(8f, 2.4f);
        public Vector2 knockback = new(10f, 13f);
        public Color warningColor = new(1f, 0.55f, 0.45f);
    }
}
