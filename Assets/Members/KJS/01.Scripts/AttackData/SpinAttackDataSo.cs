using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "SpinAttackDataSo", menuName = "SO/EnemyAttack/Spin")]
    public class SpinAttackDataSo : EnemyAttackDataSo
    {
        public float radius = 2.2f;
        public float spinDuration = 0.8f;
        public float spinSpeed = 900f;

        [Header("Spiral volley")]
        public SpirulinaOrb orbPrefab;
        [Range(3, 12)] public int shotsPerRing = 6;
        [Min(0.1f)] public float orbSpeed = 5.6f;
        [Min(0.1f)] public float orbLifetime = 1.65f;
        [Range(0.1f, 0.9f)] public float secondRingAt = 0.48f;
    }
}
