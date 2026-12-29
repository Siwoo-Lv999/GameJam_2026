using System;
using _LumenLib.PoolingSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    // 피해 없이 닿은 플레이어를 위로 띄우고 터지는 방울
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyBubble : PoolingObject
    {
        [SerializeField] private LayerMask whatIsTarget;

        /// <summary>터지거나 사라져 풀로 돌아갈 때</summary>
        public event Action<EnemyBubble> OnReturned;

        private Rigidbody2D _body;
        private float _liftSpeed;
        private bool _isDone;
        private SpriteRenderer _surface;
        private Vector2 _size;
        private float _born, _next, _expire;
        private static readonly Color Foam = new Color32(121,241,255,255);

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _surface = GetComponent<SpriteRenderer>();
            if (_surface) _size = _surface.size;
        }

        public override void Init()
        {
            _isDone = false;
            _next = 0f;
            if (_surface) _surface.size = _size;
        }

        public override void OnPush() => OnReturned?.Invoke(this);

        private void Update()
        {
            if (_isDone) return;
            if (Time.time >= _expire)
            {
                ReturnToPool();
                return;
            }
            if (!_surface) return;
            float age = Time.time - _born;
            float wave = .07f * Mathf.Sin(age*13) + .16f * Mathf.Max(0,1-age/.16f);
            _surface.size = Vector2.Scale(_size,new Vector2(1-wave,1+wave));
            if (Time.time < _next) return;
            _next = Time.time + .19f;
            Modules.CombatParticles.Instance.Trace(transform.position,
                new Vector2(.23f*Mathf.Sin(age*17),.66f),Foam,.14f,true);
        }

        public void Release(Vector2 velocity, float liftSpeed, float lifetime)
        {
            EnemySfx.Play(EnemySfx.Cue.Shot, transform.position);
            _liftSpeed = liftSpeed;
            _born = Time.time;
            _expire = _born + lifetime;
            _body.linearVelocity = velocity;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            int layer = other.gameObject.layer;
            if (_isDone || layer == gameObject.layer) return;

            bool isTarget = (whatIsTarget & (1 << layer)) != 0;
            if (isTarget && other.TryGetComponent(out HealthModule player))
                PlayerEffects.Get(player).Launch(new Vector2(other.attachedRigidbody.linearVelocityX, _liftSpeed));
            else if (other.isTrigger)
                return;

            _isDone = true;
            EnemySfx.Play(EnemySfx.Cue.Pop, transform.position);
            Modules.CombatParticles.Instance.Pulse(transform.position,Foam,1.45f);
            Modules.CombatParticles.Instance.Splash(transform.position, Vector2.up,Foam,7);
            ReturnToPool();
        }
    }
}
