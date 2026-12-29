using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemyLeapAttackModule : EnemyBodyAttackModule
    {
        private const float MaxLeapTime = 1.5f;

        private LeapAttackDataSo _data;
        private Vector2 _target;
        private Vector2 _direction;
        private float _endTime;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<LeapAttackDataSo>();
        }

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            _target = target;
        }

        public override void Execute()
        {
            if (_detection.HasTarget) _target = _detection.TargetPosition;
            _direction = _target.x < _enemy.transform.position.x ? Vector2.left : Vector2.right;
            _endTime = Time.time + MaxLeapTime;

            _movement.LookAt(_target);
            _movement.SetVelocity(_direction * _data.leapSpeed);
            _movement.Jump(_data.jumpSpeed);
            _enemy.Motion?.Leap(_direction);
            Tick();
        }

        public override void Tick()
        {
            if (_movement.HasLanded) EnemySfx.Play(EnemySfx.Cue.Landing, _enemy.transform.position);
            if (TryHit() || _movement.HasLanded || Time.time >= _endTime)
                Finish();
            // 벽을 계속 밀면 마찰 때문에 벽에 붙어 안 떨어진다.
            else if (_movement.IsBlocked(_direction))
                _movement.Stop();
        }
    }
}
