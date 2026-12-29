using System;
using System.Collections;
using Members.PSW._01.Code.CombatSystem;
using Members.PSW._01.Code.PlayerSystem.States;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem
{
    /// <summary>
    /// 플레이어가 죽은 자리에 남는 그림자. 가까이 오면 벽을 통과해 쫓아와서 멈칫한 뒤 돌진한다.
    /// 갈고리 없이도 잡을 수 있게 스스로 다가온다.
    /// </summary>
    [RequireComponent(typeof(HealthModule), typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PlayerShadow : MonoBehaviour
    {
        private enum Phase
        {
            Float, Windup, Dash, Recover
        }

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Animator animator;
        [SerializeField] private int damage = 1;

        [Header("Chase")]
        [SerializeField] private float floatSpeed = 4.5f;
        [SerializeField] private float detectDistance = 15f;
        [Tooltip("죽은 자리에서 이보다 멀어지면 포기하고 돌아간다")]
        [SerializeField] private float leashDistance = 22f;

        [Header("Dash")]
        [SerializeField] private float dashDistance = 5f;
        [SerializeField] private float windupTime = 0.55f;
        [SerializeField] private float dashSpeed = 17f;
        [SerializeField] private float dashTime = 0.35f;
        [SerializeField] private float recoverTime = 0.9f;

        [Header("Visual")]
        [SerializeField] private Color windupColor = new(1f, 0.35f, 0.45f);
        [SerializeField] private float fadeTime = 0.5f;

        private const float HitTime = 0.12f;
        private const float HitRecoilSpeed = 5f;
        private const float TurnSpeed = 14f;

        private static readonly int IsDashing = Animator.StringToHash("IsDashing");

        public event Action OnDefeated;

        private HealthModule _health;
        private Rigidbody2D _rb;
        private BoxCollider2D _collider;
        private PlayerController _player;
        private HealthModule _playerHealth;
        private Collider2D _playerCollider;

        private Phase _phase;
        private float _phaseTime;
        private bool _isChasing;
        private Vector2 _home;
        private Vector2 _dashDirection;
        private Color _color;
        private Vector3 _bodyPosition;
        private float _hitEnd;

        private void Awake()
        {
            _health = GetComponent<HealthModule>();
            _rb = GetComponent<Rigidbody2D>();
            _collider = GetComponent<BoxCollider2D>();
            _home = transform.position;
            _color = body.color;
            _bodyPosition = body.transform.localPosition;

            _health.OnDamage += HandleDamage;
            _health.OnDead += HandleDead;
        }

        private void OnDestroy()
        {
            _health.OnDamage -= HandleDamage;
            _health.OnDead -= HandleDead;
        }

        public void Setup(PlayerController player)
        {
            _player = player;
            _playerHealth = player.GetComponent<HealthModule>();
            _playerCollider = player.GetComponent<Collider2D>();
        }

        private void FixedUpdate()
        {
            if (_player == null || _health.IsDead) return;

            _phaseTime += Time.fixedDeltaTime;
            Vector2 toPlayer = _player.Rb.position - _rb.position;

            // 쉬거나 쓰러진 플레이어는 건드리지 않는다
            bool canFight = _player.CurrentState is not (PlayerState.Rest or PlayerState.Dead);
            if (!canFight && _phase != Phase.Float) SetPhase(Phase.Float);

            switch (_phase)
            {
                case Phase.Float:
                    Float(toPlayer, canFight);
                    break;
                case Phase.Windup:
                    Move(Vector2.zero);
                    if (_phaseTime < windupTime) break;
                    _dashDirection = toPlayer.normalized;
                    Face(_dashDirection.x);
                    SetPhase(Phase.Dash);
                    break;
                case Phase.Dash:
                    _rb.linearVelocity = _dashDirection * dashSpeed;
                    if (_phaseTime >= dashTime) SetPhase(Phase.Recover);
                    break;
                case Phase.Recover:
                    Move(Vector2.zero);
                    if (_phaseTime >= recoverTime) SetPhase(Phase.Float);
                    break;
            }

            if (canFight && _collider.bounds.Intersects(_playerCollider.bounds))
                _playerHealth.CastDamage(damage);
        }

        private void Float(Vector2 toPlayer, bool canFight)
        {
            float distance = toPlayer.magnitude;
            float homeDistance = Vector2.Distance(_player.Rb.position, _home);
            _isChasing = canFight && homeDistance < leashDistance && (_isChasing || distance < detectDistance);

            Vector2 move = _isChasing ? toPlayer : _home - _rb.position;
            Face(move.x);
            Move(Vector2.ClampMagnitude(move * 2f, floatSpeed));

            if (_isChasing && distance < dashDistance) SetPhase(Phase.Windup);
        }

        private void Move(Vector2 velocity) =>
            _rb.linearVelocity = Vector2.Lerp(_rb.linearVelocity, velocity, TurnSpeed * Time.fixedDeltaTime);

        private void Face(float x)
        {
            if (Mathf.Abs(x) > 0.1f)
                body.transform.localRotation = Quaternion.Euler(0f, x < 0f ? 180f : 0f, 0f);
        }

        private void SetPhase(Phase phase)
        {
            _phase = phase;
            _phaseTime = 0f;
            animator.SetBool(IsDashing, phase == Phase.Dash);
        }

        private void Update()
        {
            if (_health.IsDead) return;

            float windup = _phase == Phase.Windup ? Mathf.Clamp01(_phaseTime / windupTime) : 0f;
            // 돌진하기 전에는 붉어지면서 떤다
            float shake = Mathf.Sin(Time.time * 70f) * 0.05f * windup;
            float bob = Mathf.Sin(Time.time * 2.5f) * 0.08f;
            body.transform.localPosition = _bodyPosition + new Vector3(shake, bob);
            body.color = Time.time < _hitEnd ? Color.white : Color.Lerp(_color, windupColor, windup);
        }

        private void HandleDamage()
        {
            _hitEnd = Time.time + HitTime;
            if (_phase != Phase.Dash)
                _rb.linearVelocity = (_rb.position - _player.Rb.position).normalized * HitRecoilSpeed;
        }

        private void HandleDead()
        {
            _collider.enabled = false;
            _rb.linearVelocity = Vector2.zero;
            OnDefeated?.Invoke();
            StartCoroutine(Fade());
        }

        private IEnumerator Fade()
        {
            Vector3 scale = body.transform.localScale;
            for (float time = 0f; time < fadeTime; time += Time.deltaTime)
            {
                float progress = time / fadeTime;
                body.transform.localScale = scale * (1f + 0.5f * progress);
                body.color = new Color(1f, 1f, 1f, 1f - progress);
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
