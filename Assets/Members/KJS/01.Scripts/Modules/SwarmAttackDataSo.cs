using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    [CreateAssetMenu(menuName = "SO/EnemyAttack/Swarm")]
    public sealed class SwarmAttackDataSo : EnemyAttackDataSo
    {
        public enum Style
        {
            Fan, Drill, Bloom, Spiral,
            ShockDash, ClosingFan, Pincer, BrokenRing, Sweep, SporeBurst, Sniper, TwinSpiral
        }
        public Style style;
        public Color tint = Color.white;
        public EnemyProjectile shot;
        [Min(1)] public int waves = 2;
        [Min(1)] public int rays = 5;
        public float spacing = 18;
        public float step = 9;
        public float interval = .3f;
        public float speed = 6;
        public float lifetime = 3;
        public float distance = 5;
        public float dashDuration = .36f;
    }
}
