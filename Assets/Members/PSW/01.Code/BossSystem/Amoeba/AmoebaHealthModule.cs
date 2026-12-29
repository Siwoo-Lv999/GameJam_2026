using Members.PSW._01.Code.CombatSystem;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    /// <summary>아메바 하나의 체력. 아메바마다 따로 줄어든다.</summary>
    public class AmoebaHealthModule : HealthModule
    {
        /// <summary>켜면 맞아도 체력이 줄지 않는다</summary>
        public bool IsInvincible { get; set; }

        public float Ratio => MaxHealth > 0 ? (float)Health / MaxHealth : 0f;

        public override void CastDamage(int value)
        {
            if (IsInvincible || value <= 0) return;

            base.CastDamage(value);
        }
    }
}
