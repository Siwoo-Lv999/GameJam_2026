using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "LeapAttackDataSo", menuName = "SO/EnemyAttack/Leap")]
    public class LeapAttackDataSo : EnemyAttackDataSo
    {
        public float leapSpeed = 4f;
        public float jumpSpeed = 3.5f;
    }
}
