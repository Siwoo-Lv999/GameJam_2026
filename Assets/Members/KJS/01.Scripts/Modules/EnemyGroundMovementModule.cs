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
        private float _hopFloor, _hopUntil;
        private bool _attackHop;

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

        internal void AttackHop(float height)
        {
            if (!HasLanded || Gravity <= 0 || !_rigidbody.simulated || _attackHop) return;
            Bounds bounds = _body.bounds;
            Vector2 top = new(bounds.center.x, bounds.max.y + .02f);
            if (Physics2D.BoxCast(top, new Vector2(bounds.size.x*.94f,.02f), 0,
                    Vector2.up, SolidFilter, _groundHits, height+.04f) > 0)
                height = Mathf.Min(height, _groundHits[0].distance-.04f);
            if (height < .08f) return;

            _hopFloor = bounds.min.y;
            float speed = Mathf.Sqrt(2f*Gravity*height);
            _hopUntil = Time.time + 2f*speed/Gravity + .08f;
            _attackHop = true;
            Jump(speed);
        }

        protected override void ApplyVelocity()
        {
            if (_attackHop && (HasLanded || Time.time >= _hopUntil)) _attackHop = false;
            if (_velocity.x == 0f) return;
            _rigidbody.linearVelocityX = IsLedgeAhead(Vector2.right * Mathf.Sign(_velocity.x)) ? 0f : _velocity.x;
        }

        // 발 바로 앞에 디딜 땅이 있는지 본다.
        public override bool IsLedgeAhead(Vector2 direction)
        {
            if (!stopAtLedge || direction.x == 0f) return false;

            Bounds bounds = _body.bounds;
            if (_attackHop && Time.time < _hopUntil)
            {
                // Probe from the launch floor, not the airborne feet. Keep support under
                // the next step even if a hit stops the attack in the middle of a gap.
                float side = Mathf.Sign(direction.x);
                float step = Mathf.Abs(_velocity.x)*Time.fixedDeltaTime + .12f;
                float x = bounds.center.x + side*step;
                float top = Mathf.Max(bounds.min.y,_hopFloor) + .12f;
                if (HasSupport(x,top)) return false;
                float reach = bounds.extents.x*.85f;
                return !HasSupport(x+side*reach,top) && !HasSupport(x-side*reach,top);
            }
            Vector2 foot = new(bounds.center.x + Mathf.Sign(direction.x) * (bounds.extents.x + 0.1f), bounds.min.y + 0.1f);
            return Physics2D.Raycast(foot, Vector2.down, SolidFilter, _groundHits, 0.4f) == 0;
        }

        private bool HasSupport(float x, float top)
        {
            return Physics2D.Raycast(new Vector2(x,top), Vector2.down, SolidFilter,
                _groundHits, top-_hopFloor+.3f) > 0 && _groundHits[0].normal.y > .65f;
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
