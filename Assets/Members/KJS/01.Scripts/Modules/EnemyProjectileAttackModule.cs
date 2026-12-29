using _LumenLib.ModuleSystem;
using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemyProjectileAttackModule : EnemyAttackModule
    {
        private ProjectileAttackDataSo _data;
        private Vector2 _target;

        public override bool MovesWhileAttacking => !_data.standStill;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<ProjectileAttackDataSo>();
        }

        public override void MoveInRange(Vector2 target)
        {
            if (_data.standStill) base.MoveInRange(target);
            else _movement.KeepDistance(target, _data.keepDistance);
        }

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
            _enemy.Motion?.Fire(direction);
            for (int i = 0; i < _data.projectileCount; i++)
            {
                float angle = _data.fanAngle > 0 && _data.projectileCount > 1
                    ? (i / (float)(_data.projectileCount - 1) - .5f) * _data.fanAngle
                    : 360f / _data.projectileCount * i;
                Vector2 shot = Quaternion.Euler(0f, 0f, angle) * direction;
                EnemyProjectile projectile = PoolManager.Spawn(_data.projectilePrefab, position, Quaternion.identity);
                if (_data.projectileCount > 1) projectile.transform.right = shot;
                if (_enemy.Info.name == "Volvox") projectile.EnableColony();
                else if (_enemy.Info.name == "Radiolarian") projectile.EnableSpine(shot);
                projectile.Launch(shot * _data.projectileSpeed, _enemy.Info.damage, _data.projectileLifetime);
            }
        }
    }
}
