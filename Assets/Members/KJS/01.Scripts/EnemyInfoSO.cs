using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "EnemyInfoSo", menuName = "SO/EnemyInfoSo", order = 0)]
    public class EnemyInfoSo : ScriptableObject
    {
        public string enemyName;
        public Sprite enemySprite;
        [Tooltip("그림이 왼쪽을 보고 있으면 켠다.")]
        public bool spriteFacesLeft;
        
        public float enemySpeed;
        public int health;
        public int damage;
        public float damageCooldown;
        public int maxHealth;
        public int maxDamage;

        [Header("감지와 순찰")]
        public float detectRange = 8f;
        public float loseRange = 11f;
        public float patrolRange = 3f;

        [Header("공격 (접촉 피해만 주는 적은 비워둔다)")]
        public EnemyAttackDataSo attackData;

        [Header("피격과 패링")]
        public float hitStunTime = 0.2f;
        public float parryStunTime = 1f;
        public float deadDelay = 0.3f;
    }
}
