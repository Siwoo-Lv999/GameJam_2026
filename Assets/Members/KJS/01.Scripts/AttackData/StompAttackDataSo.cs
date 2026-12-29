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

        [Header("Homing volley")]
        public TardigradeSeeker seeker;
        public float stompRange = 5.5f;
        public float shotInterval = .18f;
        public float launchTime = .3f;
        public float launchSpeed = 4f;
        public float trackTime = 1.5f;
        public float trackSpeed = 7f;
        public float turnRate = 150f;
        public float boostSpeed = 13f;
        public float shotLifetime = 3.5f;
    }
}
