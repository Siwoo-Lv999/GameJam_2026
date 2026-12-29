using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // EnemyAttackState가 Begin(준비) → Execute → IsFinished까지 Tick → End 순서로 호출한다.
    public abstract class EnemyAttackModule : MonoModule, IRespawnable
    {
        protected Enemy _enemy;
        protected EnemyMovementModule _movement;
        protected EnemyDetectionModule _detection;
        private float _readyTime;

        public EnemyAttackDataSo Data => _enemy.Info.attackData;
        public bool IsReady => Time.time >= _readyTime;
        public bool CanBeParried { get; protected set; }
        public virtual bool IsFinished => true;
        /// <summary>맞아도 끊기지 않는 구간인지. EnemyAttackState가 정한다.</summary>
        public bool IsCommitted { get; set; }
        /// <summary>준비가 끝나 실제로 공격했는지. 그 전에 끊기면 쿨타임이 돌지 않는다.</summary>
        public bool HasExecuted { get; set; }
        /// <summary>플레이어를 붙잡거나 오래 이어지는 공격은 때려서 끊을 수 있다.</summary>
        public virtual bool BreaksOnHit => false;
        public virtual bool MovesWhileAttacking => false;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _enemy = (Enemy)owner;
            _movement = owner.GetModule<EnemyMovementModule>();
            _detection = owner.GetModule<EnemyDetectionModule>();
        }

        public void Respawn() => _readyTime = 0f;

        protected T GetData<T>() where T : EnemyAttackDataSo
        {
            if (Data is T data) return data;

            Debug.LogError($"[{_enemy.name}] EnemyInfoSo의 attackData에 {typeof(T).Name}를 연결하세요.", this);
            return null;
        }

        // 사거리 안에서 공격을 기다리는 동안의 움직임
        public virtual void MoveInRange(Vector2 target)
        {
            _movement.Stop();
            _movement.LookAt(target);
        }

        public virtual void Begin(Vector2 target) => CanBeParried = Data.canBeParried;

        public abstract void Execute();

        public virtual void Tick() { }

        public virtual void End()
        {
            CanBeParried = false;
            IsCommitted = false;
            if (HasExecuted) _readyTime = Time.time + _enemy.Info.damageCooldown;
        }
    }
}
