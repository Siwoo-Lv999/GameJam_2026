using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemyAreaAttackModule : EnemyAttackModule
    {
        [SerializeField] private AttackModule attackModule;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            GetData<AreaAttackDataSo>();
            if (attackModule == null) attackModule = owner.GetComponentInChildren<AttackModule>();
        }

        public override void Execute()
        {
            CanBeParried = false;
            attackModule.TryAttack(_enemy.transform.position, _enemy.Info.damage);
        }
    }
}
