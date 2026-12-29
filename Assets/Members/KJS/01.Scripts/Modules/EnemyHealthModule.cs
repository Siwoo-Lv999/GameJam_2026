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
        private EnemyAttackModule _attack;
        private int _lastHealth;
        private float _nextStaggerTime;

        public HealthModule Health => healthModule;
        public float HealthScale { get; private set; } = 1f;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _enemy = (Enemy)owner;
            _guard = owner.GetModule<EnemyGuardModule>();
            _attack = owner.GetModule<EnemyAttackModule>();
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

        /// <summary>EnemyInfoSo의 최대 체력에 scale을 곱하고 체력을 가득 채운다.</summary>
        public void SetHealthScale(float scale)
        {
            HealthScale = scale;
            healthModule.SetMaxHealth(Mathf.RoundToInt(_enemy.Info.maxHealth * scale));
            _lastHealth = healthModule.Health;
        }

        public void Respawn()
        {
            _nextStaggerTime = 0f;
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

            if (healthModule.Health <= 0 || !CanStagger()) return;
            _nextStaggerTime = Time.time + _enemy.Info.staggerInterval;
            _enemy.ChangeState(EnemyStateType.Hit);
        }

        // 계속 맞기만 하다 죽지 않도록 연달아 굳지 않게 한다.
        private bool CanStagger()
        {
            // 스턴 중에 맞아도 스턴이 짧아지지 않게 한다.
            if (_enemy.CurrentState == EnemyStateType.Stun || _enemy.Info.neverStaggers) return false;

            if (_attack != null && _enemy.CurrentState == EnemyStateType.Attack)
            {
                if (_attack.BreaksOnHit) return true;
                if (_attack.IsCommitted) return false;
            }

            return Time.time >= _nextStaggerTime;
        }

        private void HandleDead() => _enemy.ChangeState(EnemyStateType.Dead);
    }
}
