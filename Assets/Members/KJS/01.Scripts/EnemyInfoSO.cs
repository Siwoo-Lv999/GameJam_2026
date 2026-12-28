using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "EnemyInfoSo", menuName = "SO/EnemyInfoSo", order = 0)]
    public class EnemyInfoSo : ScriptableObject
    {
        public string enemyName;
        public Sprite enemySprite;
        
        public float enemySpeed;
        public int health;
        public int damage;
        public float damageCooldown;
        public int maxHealth;
        public int maxDamage;

        [Header("감지")]
        public float detectRange = 8f;
        public float loseRange = 11f;

        [Header("공격")]
        public float attackRange = 2.5f;
        public float attackWindup = 0.45f;
        public float attackRecovery = 0.3f;

        [Header("피격과 패링")]
        public float hitStunTime = 0.2f;
        public float parryStunTime = 1f;
        public float deadDelay = 0.3f;
    }
}
