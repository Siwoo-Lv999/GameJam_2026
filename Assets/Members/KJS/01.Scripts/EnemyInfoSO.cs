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
    }
}