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
        private float _nextDashTime;
        private int _dashesLeft;
        private bool _isWaiting;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<DashAttackDataSo>();
        }

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            _dashesLeft = _data.dashCount;
            _direction = Vector2.right;
            Aim(target);
        }

        public override void Execute()
        {
            if (_isWaiting && _movement is EnemyGroundMovementModule ground)
                ground.AttackHop(.38f);
            _dashesLeft--;
            _isWaiting = false;
            _startPosition = _enemy.transform.position;
            // 플레이어를 벽에 밀어붙여 거리를 다 못 가도 끝나게 한다.
            _endTime = Time.time + _data.dashDistance / _data.dashSpeed + 0.1f;
            _movement.SetVelocity(_direction * _data.dashSpeed);
            EnemySfx.Play(EnemySfx.Cue.Dash, _startPosition);
            _enemy.Motion?.Dash(_direction);
        }

        public override void Tick()
        {
            if (_isWaiting)
            {
                if (Time.time >= _nextDashTime) Execute();
                return;
            }

            Vector2 travel = (Vector2)_enemy.transform.position - _startPosition;
            float moved = _data.horizontalOnly ? Mathf.Abs(travel.x) : travel.magnitude;
            bool isDone = moved >= _data.dashDistance || Time.time >= _endTime || _movement.IsBlocked(_direction) || _movement.IsLedgeAhead(_direction);
            if (TryHit() && _data.stopOnHit) isDone = true;
            if (isDone) EndDash();
        }

        private void EndDash()
        {
            _enemy.Motion?.Brake(_dashesLeft <= 0, _data.dashInterval);
            if (_dashesLeft <= 0)
            {
                Finish();
                return;
            }

            // 연속 돌진은 매번 플레이어의 지금 위치로 다시 겨눈다.
            _movement.Stop();
            ResetHit();
            if (_detection.HasTarget) Aim(_detection.TargetPosition);
            _enemy.Motion?.Aim(_direction);
            _isWaiting = true;
            _nextDashTime = Time.time + _data.dashInterval;
        }

        private void Aim(Vector2 target)
        {
            Vector2 delta = target - (Vector2)_enemy.transform.position;
            if (_data.horizontalOnly) delta.y = 0f;
            if (delta != Vector2.zero) _direction = delta.normalized;
            _movement.LookAt(target);
        }
    }
}
