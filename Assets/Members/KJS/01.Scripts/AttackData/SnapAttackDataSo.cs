using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "SnapAttackDataSo", menuName = "SO/EnemyAttack/Snap")]
    public class SnapAttackDataSo : EnemyAttackDataSo
    {
        [Tooltip("몸 앞쪽 입의 판정 크기")]
        public Vector2 size = new(1.7f, 1.8f);
        public float holdTime = 1f;
        public Vector2 spitSpeed = new(16f, 8f);
    }
}
