using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    /// <summary>
    /// 아메바 하나의 맞는 부위. 데미지는 군체가 함께 쓰는 보스 체력으로 넘어간다.
    /// MaxHealth는 보스와 같거나 크게 둔다. 작으면 보스보다 먼저 죽은 것이 되어 맞지 않는다.
    /// </summary>
    public class AmoebaHealthModule : HealthModule
    {
        [SerializeField] private AmoebaColonyModule colony;

        public override void CastDamage(int value)
        {
            // 2페이즈로 넘어가 군체가 없어진 뒤에는 맞아도 줄어들 체력이 없다
            if (colony == null) return;

            int damage = colony.ReceiveDamage(value);

            // 때린 쪽이 체력이 줄었는지로 맞았는지 확인하므로 자기 체력도 같이 줄인다
            if (damage > 0)
                base.CastDamage(damage);
        }
    }
}
