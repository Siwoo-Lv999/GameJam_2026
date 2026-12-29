using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 공용 HealthModule을 EnemyInfoSo와 FSM에 연결한다.
    public class EnemyHealthModule : MonoModule, IRespawnable
    {
        [SerializeField] private HealthModule healthModule;
        private Enemy _enemy;
        private EnemyGuardModule _guard;
        private int _lastHealth;

        public HealthModule Health => healthModule;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _enemy = (Enemy)owner;
            _guard = owner.GetModule<EnemyGuardModule>();
            _lastHealth = _enemy.Info.maxHealth;
            if (healthModule == null) healthModule = owner.GetComponentInChildren<HealthModule>();

            // MaxHealth에 public setter가 없어 직렬화 필드로 넣는다. HealthModule.Start보다 먼저 실행돼야 한다.
            JsonUtility.FromJsonOverwrite($"{{\"<MaxHealth>k__BackingField\":{_enemy.Info.maxHealth}}}", healthModule);
            if (healthModule.MaxHealth != _enemy.Info.maxHealth)
                Debug.LogWarning($"[{owner.name}] EnemyInfoSo의 최대 체력이 적용되지 않았습니다.", this);

            healthModule.OnDamage += HandleDamage;
            healthModule.OnHeal += HandleHeal;
            healthModule.OnDead += HandleDead;
        }

        public void Respawn()
        {
            healthModule.Revive();
            _lastHealth = healthModule.Health;
        }

        private void OnDestroy()
        {
            if (healthModule == null) return;
            healthModule.OnDamage -= HandleDamage;
            healthModule.OnHeal -= HandleHeal;
            healthModule.OnDead -= HandleDead;
        }

        private void HandleHeal() => _lastHealth = healthModule.Health;

        // HealthModule은 OnDamage를 부른 뒤에 죽음을 판정하므로, 여기서 돌려주면 줄어든 피해로 살아남는다.
        private void ReturnGuardedDamage()
        {
            int lost = _lastHealth - healthModule.Health;
            int reduced = _guard != null ? _guard.Reduce(lost) : lost;
            if (lost > reduced) healthModule.Heal(lost - reduced);
            _lastHealth = healthModule.Health;
        }

        private void HandleDamage()
        {
            ReturnGuardedDamage();

            // 스턴 중에 맞아도 스턴이 짧아지지 않게 한다.
            if (healthModule.Health <= 0 || _enemy.CurrentState == EnemyStateType.Stun) return;
            _enemy.ChangeState(EnemyStateType.Hit);
        }

        private void HandleDead() => _enemy.ChangeState(EnemyStateType.Dead);
    }
}
