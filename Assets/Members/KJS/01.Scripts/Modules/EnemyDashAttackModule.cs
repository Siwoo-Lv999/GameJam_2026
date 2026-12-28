using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemyDashAttackModule : EnemyBodyAttackModule
    {
        private DashAttackDataSo _data;
        private Vector2 _direction;
        private Vector2 _startPosition;
        private float _endTime;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<DashAttackDataSo>();
        }

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            Vector2 delta = target - (Vector2)_enemy.transform.position;
            if (_data.horizontalOnly) delta.y = 0f;
            _direction = delta.normalized;
            if (_direction == Vector2.zero) _direction = Vector2.right;
        }

        public override void Execute()
        {
            _startPosition = _enemy.transform.position;
            // 플레이어를 벽에 밀어붙여 거리를 다 못 가도 끝나게 한다.
            _endTime = Time.time + _data.dashDistance / _data.dashSpeed + 0.1f;
            _movement.SetVelocity(_direction * _data.dashSpeed);
        }

        public override void Tick()
        {
            float moved = Vector2.Distance(_startPosition, _enemy.transform.position);
            if (moved >= _data.dashDistance || Time.time >= _endTime || _movement.IsBlocked(_direction) || _movement.IsLedgeAhead(_direction))
                Finish();

            if (TryHit() && _data.stopOnHit) Finish();
        }
    }
}
