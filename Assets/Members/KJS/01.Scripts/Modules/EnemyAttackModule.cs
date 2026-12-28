using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 공용 AttackModule에 쿨타임과 패링 가능 구간을 더한다.
    public class EnemyAttackModule : MonoModule
    {
        [SerializeField] private AttackModule attackModule;
        private Enemy _enemy;
        private float _readyTime;

        public bool IsReady => Time.time >= _readyTime;
        public bool IsWindingUp { get; private set; }

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _enemy = (Enemy)owner;
            if (attackModule == null) attackModule = owner.GetComponentInChildren<AttackModule>();
        }

        public void BeginWindup() => IsWindingUp = true;

        public void Strike()
        {
            IsWindingUp = false;
            attackModule.TryAttack(_enemy.transform.position, _enemy.Info.damage);
        }

        public void EndAttack()
        {
            IsWindingUp = false;
            _readyTime = Time.time + _enemy.Info.damageCooldown;
        }
    }
}
