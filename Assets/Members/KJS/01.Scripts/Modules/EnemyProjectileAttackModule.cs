using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemyProjectileAttackModule : EnemyAttackModule
    {
        private ProjectileAttackDataSo _data;
        private Vector2 _target;

        public override bool MovesWhileAttacking => true;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<ProjectileAttackDataSo>();
        }

        public override void MoveInRange(Vector2 target) => _movement.KeepDistance(target, _data.keepDistance);

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            _target = target;
        }

        public override void Execute()
        {
            if (_detection.HasTarget) _target = _detection.TargetPosition;

            Vector2 position = _enemy.transform.position;
            Vector2 direction = (_target - position).normalized;
            EnemyProjectile projectile = Instantiate(_data.projectilePrefab, position, Quaternion.identity);
            projectile.Launch(direction * _data.projectileSpeed, _enemy.Info.damage, _data.projectileLifetime);
        }
    }
}
