using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "StompAttackDataSo", menuName = "SO/EnemyAttack/Stomp")]
    public class StompAttackDataSo : EnemyAttackDataSo
    {
        public Vector2 waveSize = new(0.6f, 0.5f);
        public float waveSpeed = 9f;
        [Tooltip("한쪽으로 퍼지는 거리. 벽과 낭떠러지에서 멈춘다.")]
        public float waveReach = 7f;
        public float popSpeed = 11f;
    }
}
