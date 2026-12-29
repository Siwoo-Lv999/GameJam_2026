using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "ProjectileAttackDataSo", menuName = "SO/EnemyAttack/Projectile")]
    public class ProjectileAttackDataSo : EnemyAttackDataSo
    {
        public EnemyProjectile projectilePrefab;
        public float projectileSpeed = 4f;
        public float projectileLifetime = 5f;
        public float keepDistance = 5f;
        [Tooltip("2 이상이면 360도로 고르게 나눠 쏜다.")]
        public int projectileCount = 1;
        public bool standStill;
        [Tooltip("Total spread in degrees. Zero keeps the full radial pattern.")]
        [Range(0f, 360f)] public float fanAngle;
    }
}
