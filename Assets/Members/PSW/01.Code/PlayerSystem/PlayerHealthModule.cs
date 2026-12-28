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

        /// <summary>지금부터 duration초 동안 데미지를 받지 않는다. 이미 더 길게 무적이면 그대로 둔다.</summary>
        public void StartInvincible(float duration) =>
            _invincibleEnd = Mathf.Max(_invincibleEnd, Time.time + duration);

        public override void CastDamage(int value)
        {
            if (value <= 0 || IsInvincible) return;

            StartInvincible(invincibleTime);
            base.CastDamage(Mathf.Min(value, MaxDamagePerHit));
        }
    }
}
