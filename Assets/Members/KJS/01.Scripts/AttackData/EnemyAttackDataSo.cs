using UnityEngine;

namespace Members.KJS._01.Scripts
{
    public abstract class EnemyAttackDataSo : ScriptableObject
    {
        public float attackRange = 2.5f;
        public float windup = 0.45f;
        public float recovery = 0.3f;
        public bool canBeParried = true;
    }
}
