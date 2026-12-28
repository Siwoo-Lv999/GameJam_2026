using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemyMovementModule : MonoModule
    {
        private Rigidbody2D _rigidbody;
        private SpriteRenderer _visual;
        private float _speed;
        private float _direction;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            EnemyInfoSo info = ((Enemy)owner).Info;
            _speed = info.enemySpeed;
            _rigidbody = owner.GetComponent<Rigidbody2D>();
            _rigidbody.freezeRotation = true;
            _visual = owner.GetComponentInChildren<SpriteRenderer>();
            if (_visual != null && info.enemySprite != null) _visual.sprite = info.enemySprite;
        }

        public void MoveTo(Vector2 target)
        {
            float deltaX = target.x - _rigidbody.position.x;
            _direction = Mathf.Abs(deltaX) < 0.1f ? 0f : Mathf.Sign(deltaX);
            LookAt(target);
        }

        public void LookAt(Vector2 target)
        {
            float deltaX = target.x - _rigidbody.position.x;
            if (_visual != null && Mathf.Abs(deltaX) > 0.1f) _visual.flipX = deltaX < 0f;
        }

        public void Stop()
        {
            _direction = 0f;
            _rigidbody.linearVelocityX = 0f;
        }

        public void DisablePhysics()
        {
            Stop();
            _rigidbody.simulated = false;
        }

        private void FixedUpdate()
        {
            if (_rigidbody != null && _direction != 0f)
                _rigidbody.linearVelocityX = _direction * _speed;
        }
    }
}
