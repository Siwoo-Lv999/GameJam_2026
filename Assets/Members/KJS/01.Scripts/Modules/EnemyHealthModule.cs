using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 공용 HealthModule을 EnemyInfoSo와 FSM에 연결한다.
    public class EnemyHealthModule : MonoModule
    {
        [SerializeField] private HealthModule healthModule;
        private Enemy _enemy;

        public HealthModule Health => healthModule;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _enemy = (Enemy)owner;
            if (healthModule == null) healthModule = owner.GetComponentInChildren<HealthModule>();

            // MaxHealth에 public setter가 없어 직렬화 필드로 넣는다. HealthModule.Start보다 먼저 실행돼야 한다.
            JsonUtility.FromJsonOverwrite($"{{\"<MaxHealth>k__BackingField\":{_enemy.Info.maxHealth}}}", healthModule);
            if (healthModule.MaxHealth != _enemy.Info.maxHealth)
                Debug.LogWarning($"[{owner.name}] EnemyInfoSo의 최대 체력이 적용되지 않았습니다.", this);

            healthModule.OnDamage += HandleDamage;
            healthModule.OnDead += HandleDead;
        }

        private void OnDestroy()
        {
            if (healthModule == null) return;
            healthModule.OnDamage -= HandleDamage;
            healthModule.OnDead -= HandleDead;
        }

        private void HandleDamage()
        {
            // 스턴 중에 맞아도 스턴이 짧아지지 않게 한다.
            if (healthModule.Health <= 0 || _enemy.CurrentState == EnemyStateType.Stun) return;
            _enemy.ChangeState(EnemyStateType.Hit);
        }

        private void HandleDead() => _enemy.ChangeState(EnemyStateType.Dead);
    }
}
