using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem
{
    /// <summary>공격의 데미지와 상관없이 한 번에 체력이 1만 줄고, 맞은 뒤 잠깐 동안은 데미지를 받지 않는다.</summary>
    public class PlayerHealthModule : HealthModule
    {
        private const int MaxDamagePerHit = 1;

        [Tooltip("맞은 뒤 데미지를 받지 않는 시간(초)")]
        [SerializeField] private float invincibleTime = 1f;

        public bool IsInvincible => Time.time < _invincibleEnd;

        private float _invincibleEnd;

        public override void CastDamage(int value)
        {
            if (value <= 0 || IsInvincible) return;

            _invincibleEnd = Time.time + invincibleTime;
            base.CastDamage(Mathf.Min(value, MaxDamagePerHit));
        }
    }
}
