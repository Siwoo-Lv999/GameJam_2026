using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public abstract class EnemyMovementModule : MonoModule, IRespawnable
    {
        protected const float PatrolSpeedRate = 0.5f;

        private readonly ContactPoint2D[] _contacts = new ContactPoint2D[8];
        private SpriteRenderer _visual;
        private bool _facesLeft;
        private int _playerLayer;

        // 적과 플레이어, 트리거를 뺀 지형
        public ContactFilter2D SolidFilter { get; private set; }

        protected Rigidbody2D _rigidbody;
        protected float _speed;
        protected float _patrolRange;
        protected Vector2 _home;
        protected Vector2 _velocity;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            EnemyInfoSo info = ((Enemy)owner).Info;
            _speed = info.enemySpeed;
            _patrolRange = info.patrolRange;
            _facesLeft = info.spriteFacesLeft;
            _home = owner.transform.position;
            _playerLayer = LayerMask.NameToLayer("Player");
            ContactFilter2D filter = new() { useTriggers = false };
            filter.SetLayerMask(~LayerMask.GetMask("Player", "Enemy"));
            SolidFilter = filter;
            _rigidbody = owner.GetComponent<Rigidbody2D>();
            _rigidbody.freezeRotation = true;
            _visual = owner.GetComponentInChildren<SpriteRenderer>();
            if (_visual != null && info.enemySprite != null) _visual.sprite = info.enemySprite;
        }

        public void Respawn()
        {
            _home = _rigidbody.transform.position;
            _velocity = _push = Vector2.zero;
            _remainingPush = 0f;
            _rigidbody.simulated = true;
            _rigidbody.linearVelocity = Vector2.zero;
        }

        public abstract void Patrol();
        public abstract void MoveTo(Vector2 target);
        public abstract void KeepDistance(Vector2 target, float distance);
        protected abstract void ApplyVelocity();

        public void SetVelocity(Vector2 velocity) => _velocity = velocity;

        public void Jump(float speed) => _rigidbody.linearVelocityY = speed;

        public float Gravity => -Physics2D.gravity.y * _rigidbody.gravityScale;
        public bool IsFalling => _rigidbody.linearVelocityY <= 0.01f;
        public bool HasLanded => IsFalling && IsBlocked(Vector2.down);

        public virtual void Stop() => _velocity = Vector2.zero;

        // 천장에 거꾸로 붙은 적은 좌우가 뒤집히므로 몸 기준으로 방향을 잰다.
        public void LookAt(Vector2 target)
        {
            float side = Vector2.Dot(target - _rigidbody.position, _rigidbody.transform.right);
            if (_visual != null && Mathf.Abs(side) > 0.1f) _visual.flipX = side < 0f != _facesLeft;
        }

        public void DisablePhysics()
        {
            Stop();
            _rigidbody.simulated = false;
        }

        public virtual bool IsLedgeAhead(Vector2 direction) => false;

        // 플레이어는 벽으로 치지 않는다.
        public bool IsBlocked(Vector2 direction)
        {
            int count = _rigidbody.GetContacts(_contacts);
            for (int i = 0; i < count; i++)
            {
                ContactPoint2D contact = _contacts[i];
                Collider2D other = contact.rigidbody == _rigidbody ? contact.otherCollider : contact.collider;
                if (other.gameObject.layer == _playerLayer) continue;

                bool isAhead = Vector2.Dot(contact.point - _rigidbody.worldCenterOfMass, direction) > 0f;
                if (isAhead && Mathf.Abs(Vector2.Dot(contact.normal, direction)) > 0.7f) return true;
            }

            return false;
        }

        private Vector2 _push;
        private float _remainingPush;

        public void Knockback(Vector2 direction, float distance)
        {
            if (this is EnemyFixedMovementModule || !_rigidbody.simulated) return;
            if (this is EnemyGroundMovementModule) direction.y = 0f;
            if (direction == Vector2.zero) return;
            _push = direction * (distance / 0.1f);
            _remainingPush = 0.1f;
        }

        private void FixedUpdate()
        {
            if (_rigidbody == null || !_rigidbody.simulated) return;
            if (_remainingPush > 0f)
            {
                float step = Mathf.Min(_remainingPush, Time.fixedDeltaTime);
                _remainingPush -= step;
                Vector2 speed = _push * (step / Time.fixedDeltaTime);
                if (this is EnemyGroundMovementModule)
                    _rigidbody.linearVelocityX = IsLedgeAhead(_push.normalized) ? 0f : speed.x;
                else
                    _rigidbody.linearVelocity = speed;
                return;
            }
            if (_push != Vector2.zero)
            {
                _rigidbody.linearVelocityX = 0f;
                _push = Vector2.zero;
            }
            ApplyVelocity();
        }
    }
}
