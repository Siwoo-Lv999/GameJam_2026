using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemyFloatMovementModule : EnemyMovementModule
    {
        [SerializeField, Min(0)] private float groundClearance;
        private readonly RaycastHit2D[] _floorHits = new RaycastHit2D[1];

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _rigidbody.gravityScale = 0f;
        }

        public override void Patrol()
        {
            float angle = Time.time * PatrolSpeedRate;
            Vector2 drift = new Vector2(Mathf.Sin(angle), Mathf.Sin(angle * 2f) * 0.3f) * _patrolRange;
            Vector2 target = _home + drift;

            _velocity = Vector2.ClampMagnitude(target - _rigidbody.position, _speed * PatrolSpeedRate);
            LookAt(target);
        }

        public override void MoveTo(Vector2 target)
        {
            Vector2 delta = target - _rigidbody.position;
            _velocity = delta.magnitude < 0.1f ? Vector2.zero : delta.normalized * _speed;
            LookAt(target);
        }

        public override void KeepDistance(Vector2 target, float distance)
        {
            Vector2 delta = target - _rigidbody.position;
            // 목표 거리에 가까울수록 느려져서 앞뒤로 떨지 않는다.
            _velocity = delta.normalized * (Mathf.Clamp(delta.magnitude - distance, -1f, 1f) * _speed);
            LookAt(target);
        }

        public override void Stop()
        {
            base.Stop();
            _rigidbody.linearVelocity = Vector2.zero;
        }

        protected override void ApplyVelocity()
        {
            Vector2 velocity = _velocity;
            // Leave full-speed dives intact. Return to hovering after the strike.
            if (groundClearance > 0 && velocity.sqrMagnitude <= _speed * _speed + .01f &&
                _rigidbody.Cast(Vector2.down, SolidFilter, _floorHits, groundClearance) > 0)
            {
                float gap = groundClearance - _floorHits[0].distance;
                velocity.y = Mathf.Max(velocity.y, Mathf.Min(_speed, gap * 6f));
            }
            _rigidbody.linearVelocity = velocity;
        }
    }
}
