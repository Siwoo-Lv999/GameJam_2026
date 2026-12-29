using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 몸에 닿은 대상에게 damageCooldown 간격으로 피해를 준다.
    public class EnemyContactDamageModule : MonoModule
    {
        private Enemy _enemy;
        private EnemyDetectionModule _detection;
        private float _readyTime;
        private EnemyGroundMovementModule _ground;
        private float _nextHop;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _enemy = (Enemy)owner;
            _detection = owner.GetModule<EnemyDetectionModule>();
            _ground = owner.GetModule<EnemyMovementModule>() as EnemyGroundMovementModule;
        }

        private void Update()
        {
            if (_enemy == null || _enemy.IsDead || _enemy.CurrentState == EnemyStateType.Stun) return;
            if (Time.time < _readyTime) return;
            if (_ground && _enemy.CurrentState == EnemyStateType.Chase &&
                Time.time >= _nextHop && _detection.IsTargetInRange(2.35f))
            {
                _nextHop = Time.time + .78f;
                _ground.AttackHop(.29f);
            }
            if (!_detection.TryGetTouchingTarget(out HealthModule target, 1.1f)) return;

            _readyTime = Time.time + _enemy.Info.damageCooldown;
            _enemy.Motion?.Contact(target.transform.position);
            target.CastDamage(_enemy.Info.damage);
        }
    }
}
