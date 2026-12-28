using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemyGroundMovementModule : EnemyMovementModule
    {
        [SerializeField] private bool stopAtLedge;
        [Tooltip("0보다 크면 순찰하다가 이 시간 안팎으로 멈춰 쉰다.")]
        [SerializeField] private float wanderPause;

        private readonly List<RaycastHit2D> _groundHits = new();
        private Collider2D _body;
        private float _patrolDirection = 1f;
        private float _wanderTime;
        private bool _isPausing;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _body = owner.GetComponent<Collider2D>();
        }

        public override void Patrol()
        {
            if (_patrolRange <= 0f) return;
            if (wanderPause > 0f && UpdateWanderPause()) return;

            float offset = _rigidbody.position.x - _home.x;
            if (Mathf.Abs(offset) >= _patrolRange) _patrolDirection = -Mathf.Sign(offset);

            Vector2 forward = Vector2.right * _patrolDirection;
            if (IsBlocked(forward) || IsLedgeAhead(forward))
            {
                // 추적하다 멀어져 벽 때문에 못 돌아가면 그 자리를 새 순찰 지점으로 삼는다.
                if (Mathf.Abs(offset) >= _patrolRange) _home = _rigidbody.position;
                _patrolDirection = -_patrolDirection;
            }

            _velocity.x = _patrolDirection * _speed * PatrolSpeedRate;
            LookAt(_rigidbody.position + Vector2.right * _patrolDirection);
        }

        public override void MoveTo(Vector2 target)
        {
            float deltaX = target.x - _rigidbody.position.x;
            _velocity.x = Mathf.Abs(deltaX) < 0.1f ? 0f : Mathf.Sign(deltaX) * _speed;
            LookAt(target);
        }

        public override void KeepDistance(Vector2 target, float distance)
        {
            float deltaX = target.x - _rigidbody.position.x;
            _velocity.x = Mathf.Sign(deltaX) * Mathf.Clamp(Mathf.Abs(deltaX) - distance, -1f, 1f) * _speed;
            LookAt(target);
        }

        public override void Stop()
        {
            base.Stop();
            _rigidbody.linearVelocityX = 0f;
        }

        protected override void ApplyVelocity()
        {
            if (_velocity.x == 0f) return;
            _rigidbody.linearVelocityX = IsLedgeAhead(Vector2.right * Mathf.Sign(_velocity.x)) ? 0f : _velocity.x;
        }

        // 발 바로 앞에 디딜 땅이 있는지 본다.
        public override bool IsLedgeAhead(Vector2 direction)
        {
            if (!stopAtLedge || direction.x == 0f) return false;

            Bounds bounds = _body.bounds;
            Vector2 foot = new(bounds.center.x + Mathf.Sign(direction.x) * (bounds.extents.x + 0.1f), bounds.min.y + 0.1f);
            return Physics2D.Raycast(foot, Vector2.down, SolidFilter, _groundHits, 0.4f) == 0;
        }

        private bool UpdateWanderPause()
        {
            if (Time.time >= _wanderTime)
            {
                _isPausing = !_isPausing;
                _wanderTime = Time.time + (_isPausing ? wanderPause : 2f) * Random.Range(0.5f, 1.5f);
                if (!_isPausing && Random.value < 0.5f) _patrolDirection = -_patrolDirection;
            }

            if (_isPausing) Stop();
            return _isPausing;
        }
    }
}
