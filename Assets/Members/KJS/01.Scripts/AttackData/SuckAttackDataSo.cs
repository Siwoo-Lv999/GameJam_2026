using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "SuckAttackDataSo", menuName = "SO/EnemyAttack/Suck")]
    public class SuckAttackDataSo : EnemyAttackDataSo
    {
        public Vector2 size = new(6f, 3f);
        public float duration = 1.5f;
        [Tooltip("플레이어의 걷는 속도보다 느려야 걸어서 빠져나올 수 있다.")]
        public float pullSpeed = 5f;
        [Tooltip("입에 닿은 플레이어를 앞으로 밀어내는 속도")]
        public Vector2 pushSpeed = new(12f, 6f);
    }
}
