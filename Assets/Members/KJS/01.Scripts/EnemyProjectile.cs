using _LumenLib.PoolingSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyProjectile : PoolingObject
    {
        [SerializeField] private LayerMask whatIsTarget;
        private Rigidbody2D _body;
        private int _damage;
        private bool _isDone;
        private Transform _colony;
        private Quaternion _colonyRotation;
        private float _nextTrail, _expire;
        private Vector2 _spine;
        private Color _swarmTint;

        internal void SetSwarmTint(Color color) => _swarmTint = color;
        private static readonly Color Rose = new Color32(255,117,174,255);

        internal void EnableSpine(Vector2 shot) => _spine = shot;

        internal void EnableColony()
        {
            _colony = transform.Find("Visual");
            if (_colony) _colonyRotation = _colony.localRotation;
        }

        private void Awake() => _body = GetComponent<Rigidbody2D>();

        // 같은 프리팹을 여러 적이 나눠 쓰므로 앞에 쏜 적이 켠 연출을 지운다.
        public override void Init()
        {
            _isDone = false;
            _nextTrail = 0f;
            _spine = Vector2.zero;
            _swarmTint = default;
            if (_colony) _colony.localRotation = _colonyRotation;
            _colony = null;
        }

        private void Update()
        {
            if (_isDone) return;
            if (Time.time >= _expire)
            {
                ReturnToPool();
                return;
            }
            if (_swarmTint.a > 0 && Time.time >= _nextTrail)
            {
                _nextTrail = Time.time+.16f;
                Modules.CombatParticles.Instance.Trace(transform.position,-transform.right*.2f,_swarmTint,.105f,true);
            }
            if (_spine != Vector2.zero && Time.time >= _nextTrail)
            {
                _nextTrail = Time.time + .115f;
                Modules.CombatParticles.Instance.Trace((Vector2)transform.position-_spine*.24f,-_spine*.26f,Rose,.105f);
            }
            if (!_colony) return;
            _colony.Rotate(0, 0, 420f * Time.deltaTime);
            if (Time.time < _nextTrail) return;
            _nextTrail = Time.time + .075f;
            Modules.CombatParticles.Instance.MintTrail(_colony.position);
        }

        public void Launch(Vector2 velocity, int damage, float lifetime)
        {
            EnemySfx.Play(EnemySfx.Cue.Shot, transform.position);
            _damage = damage;
            _expire = Time.time + lifetime;
            _body.linearVelocity = velocity;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // 투사체도 Enemy 레이어라서 적과 다른 투사체는 그냥 지나간다.
            int layer = other.gameObject.layer;
            if (_isDone || layer == gameObject.layer) return;

            bool isTarget = (whatIsTarget & (1 << layer)) != 0;
            if (isTarget && other.TryGetComponent(out HealthModule health))
                health.CastDamage(_damage);
            else if (other.isTrigger)
                return;

            _isDone = true;
            if (_swarmTint.a > 0) Modules.CombatParticles.Instance.Pulse(transform.position,_swarmTint,.66f);
            if (_spine != Vector2.zero)
                Modules.CombatParticles.Instance.Splash(transform.position,-_spine,Rose,4);
            if (_colony)
            {
                Modules.CombatParticles.Instance.Splash(_colony.position, Vector2.zero, new Color32(160,249,92,255), 9);
                Modules.CombatParticles.Instance.Ripple(_colony.position, 1.25f);
            }
            ReturnToPool();
        }
    }
}
