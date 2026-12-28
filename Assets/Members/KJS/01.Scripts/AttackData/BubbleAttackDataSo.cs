using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "BubbleAttackDataSo", menuName = "SO/EnemyAttack/Bubble")]
    public class BubbleAttackDataSo : EnemyAttackDataSo
    {
        public EnemyBubble bubblePrefab;
        [Tooltip("x는 플레이어 쪽으로 흘러가는 속도, y는 떠오르는 속도")]
        public Vector2 bubbleSpeed = new(1.5f, 0.7f);
        public float bubbleLifetime = 6f;
        [Tooltip("이보다 많아지면 가장 오래된 방울을 터뜨린다.")]
        [Min(1)] public int maxBubbles = 2;
        [Tooltip("방울에 닿은 플레이어가 떠오르는 속도")]
        public float liftSpeed = 15f;
        public float keepDistance = 3.5f;
    }
}
