using _LumenLib.PoolingSystem.Runtime;
using Members.KJS._01.Scripts.Modules;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class TardigradeSeeker : PoolingObject
    {
        [SerializeField] private LayerMask whatIsTarget;
        private static readonly Color Violet = new Color32(193,103,255,255);
        private static readonly Color Pink = new Color32(255,72,166,255);
        private Rigidbody2D _body;
        private SpriteRenderer _view;
        private Vector3 _scale;
        private Color _color;
        private HealthModule _target;
        private StompAttackDataSo _data;
        private float _age, _nextTrace;
        private int _damage;
        private bool _boosted, _done;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _view = GetComponentInChildren<SpriteRenderer>();
            _scale = _view.transform.localScale;
            _color = _view.color;
        }

        public override void Init()
        {
            _age = _nextTrace = 0f;
            _boosted = _done = false;
            _view.color = _color;
            _view.transform.localScale = _scale;
        }

        internal void Launch(HealthModule target, StompAttackDataSo data, int damage)
        {
            EnemySfx.Play(EnemySfx.Cue.Shot, transform.position);
            _target = target;
            _data = data;
            _damage = damage;
            _body.linearVelocity = transform.right * data.launchSpeed;
        }

        internal static Vector2 Steer(Vector2 velocity, Vector2 delta, float maxTurn)
        {
            if (delta.sqrMagnitude < .0001f) return velocity.normalized;
            float turn = Mathf.Clamp(Vector2.SignedAngle(velocity, delta), -maxTurn, maxTurn);
            return Quaternion.Euler(0,0,turn) * velocity.normalized;
        }

        private void FixedUpdate()
        {
            if (_done || !_data) return;
            float dt = Time.fixedDeltaTime;
            _age += dt;
            if (_age >= _data.shotLifetime) { Pop(); return; }
            if (_age < _data.launchTime) return;

            Vector2 dir = _body.linearVelocity.normalized;
            float chase = _age - _data.launchTime;
            if (chase < _data.trackTime)
            {
                if (_target && !_target.IsDead && _target.gameObject.activeInHierarchy)
                    dir = Steer(dir,(Vector2)_target.transform.position-_body.position,_data.turnRate*dt);
                _body.linearVelocity = dir * Mathf.Lerp(_data.trackSpeed, _data.trackSpeed+2f, chase/_data.trackTime);
                _body.MoveRotation(Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
            }
            else if (!_boosted)
            {
                _boosted = true;
                _view.color = new Color(1f,.45f,.8f);
                _body.linearVelocity = dir * _data.boostSpeed;
                CombatParticles.Instance.Pulse(_body.position,Pink,1f);
            }
        }

        private void Update()
        {
            if (_done || !_view) return;
            float beat = Mathf.Sin(_age*24f);
            float stretch = (_boosted ? .19f : 0) + .07f*beat;
            _view.transform.localScale = Vector3.Scale(_scale,new Vector3(1+stretch,1-stretch,1));
            _view.transform.localRotation = Quaternion.Euler(0,0,beat*(_boosted ? 3 : 9));
            if (_age < _nextTrace) return;
            _nextTrace = _age + .035f;
            Vector2 tail = -_body.linearVelocity.normalized;
            CombatParticles.Instance.Trace(_body.position+tail*.22f,tail*.23f,
                _boosted ? Pink : Violet, _boosted ? .16f : .12f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_done || other.gameObject.layer == gameObject.layer) return;
            if ((whatIsTarget.value & (1 << other.gameObject.layer)) != 0 &&
                other.TryGetComponent(out HealthModule player))
            {
                Pop();
                player.CastDamage(_damage);
            }
            else if (!other.isTrigger) Pop();
        }

        private void Pop()
        {
            _done = true;
            Color tint = _boosted ? Pink : Violet;
            CombatParticles.Instance.Splash(transform.position,-transform.right,tint,7);
            CombatParticles.Instance.Pulse(transform.position,tint,1.18f);
            ReturnToPool();
        }
    }
}
