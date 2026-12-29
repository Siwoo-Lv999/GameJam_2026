using Members.PSW._01.Code.CombatSystem;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    /// <summary>헤엄쳐 옮겨 다니거나 갈라지는 동안에는 피해를 받지 않는다.</summary>
    public class TrumpetHealthModule : HealthModule
    {
        public bool IsInvincible { get; set; }

        /// <summary>체력이 이 아래로는 줄지 않는다. 한 방에 죽어서 분열을 건너뛰지 않게 한다</summary>
        public int MinHealth { get; set; }

        public override void CastDamage(int value)
        {
            if (IsInvincible) return;

            if (Health - value < MinHealth) value = Health - MinHealth;
            if (value > 0) base.CastDamage(value);
        }
    }
}
