using System;
using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>
    /// 마우스 방향으로 갈고리를 쏜다. 지형과 고리에는 매달려 가속하고, 적(HealthModule)에게는 곧장 다가가 잠깐 멈춘다.
    /// </summary>
    public class GrappleHookModule : MonoModule
    {
        private enum HookPhase
        {
            None, Flying, Swing, Rush, Hover
        }

        [Header("Fire")]
        [Tooltip("갈고리가 걸리는 레이어 (지형, 고리, 적)")]
        [SerializeField] private LayerMask whatIsTarget;
        [SerializeField] private float range = 17f;
        [SerializeField] private float hookSpeed = 95f;
        [Tooltip("고리와 적에게 적용하는 조준 보정 반지름")]
        [SerializeField] private float aimRadius = 0.35f;
        [SerializeField] private float fireBufferTime = 0.13f;

        [Header("Swing")]
        [SerializeField] private float pullAcceleration = 85f;
        [SerializeField] private float swingAcceleration = 22f;
        [SerializeField] private float maxSpeed = 27f;
        [SerializeField] private float gravityMultiplier = 0.45f;
        [SerializeField] private float arriveDistance = 1.3f;
        [Tooltip("도착하거나 점프로 끊을 때 튀어 오르는 속도 (점프 속도 배율)")]
        [SerializeField] private float releaseJumpMultiplier = 0.62f;

        [Header("Enemy")]
        [SerializeField] private float rushSpeed = 40f;
        [Tooltip("적 콜라이더 표면까지 이 거리면 도착")]
        [SerializeField] private float rushArriveDistance = 0.8f;
        [SerializeField] private float maxRushTime = 0.8f;
        [Tooltip("적 앞에서 멈춰 있는 시간")]
        [SerializeField] private float hoverTime = 0.4f;
        [Tooltip("멈춘 뒤 이 시간이 지나야 좌우 입력으로 벗어날 수 있다")]
        [SerializeField] private float hoverMoveLockTime = 0.15f;

        [Header("Visual")]
        [SerializeField] private LineRenderer line;
        [SerializeField] private Transform hookHead;
        [SerializeField] private float ropeBend = 0.8f;

        private const float MinPointDistance = 1f;
        private const float MinEnemyDistance = 0.8f;
        private const int LinePointCount = 12;

        /// <summary>갈고리가 몸을 움직이기 시작할 때</summary>
        public event Action OnControlStarted;
        /// <summary>갈고리가 스스로 끝났을 때. Cancel로 끊으면 호출되지 않는다</summary>
        public event Action OnControlEnded;

        public bool IsControlling => _phase is HookPhase.Swing or HookPhase.Rush or HookPhase.Hover;
        /// <summary>적에게 돌진하는 중</summary>
        public bool IsRushing => _phase == HookPhase.Rush;
        /// <summary>적 앞에 멈춰 있는 중</summary>
        public bool IsHovering => _phase == HookPhase.Hover;
        /// <summary>갈고리로 다가간 적. 없으면 null</summary>
        public Collider2D Enemy { get; private set; }

        private PlayerController _player;
        private PlayerMover _mover;
        private PlayerFlip _flip;
        private PlayerDash _dash;
        private Camera _camera;

        private HookPhase _phase;
        private Vector2 _hookPoint;
        private bool _hasHit;
        private bool _isHeld;
        private float _fireBufferEnd;
        private float _phaseTime;
        private float _flyTime;
        private float _ropeLength;

        private ContactFilter2D _filter;
        private readonly List<RaycastHit2D> _hits = new();

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _player = owner as PlayerController;
            _mover = owner.GetModule<PlayerMover>();
            _flip = owner.GetModule<PlayerFlip>();
            _dash = owner.GetModule<PlayerDash>();

            _filter.SetLayerMask(whatIsTarget);
            _filter.useTriggers = true;

            line.positionCount = LinePointCount;
            SetVisual(false);

            _player.Input.OnGrapple += HandleGrapple;
        }

        private void OnDestroy()
        {
            if (_player != null)
                _player.Input.OnGrapple -= HandleGrapple;
        }

        private void HandleGrapple(bool isPressed)
        {
            _isHeld = isPressed;
            if (isPressed)
                _fireBufferEnd = Time.time + fireBufferTime;
        }

        /// <summary>피격처럼 밖에서 갈고리를 끊어야 할 때 쓴다.</summary>
        public void Cancel()
        {
            _phase = HookPhase.None;
            Enemy = null;
            SetVisual(false);
        }

        private void Release()
        {
            bool wasControlling = IsControlling;
            Cancel();

            if (wasControlling)
                OnControlEnded?.Invoke();
        }

        private void FixedUpdate()
        {
            if (Time.time < _fireBufferEnd && _phase != HookPhase.Rush)
            {
                _fireBufferEnd = 0f;
                Release();
                Fire();
            }

            _phaseTime += Time.fixedDeltaTime;

            switch (_phase)
            {
                case HookPhase.Flying: Fly(); break;
                case HookPhase.Swing: Swing(); break;
                case HookPhase.Rush: Rush(); break;
                case HookPhase.Hover: Hover(); break;
            }
        }

        #region Fire

        private void Fire()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            Vector2 origin = _player.Rb.position;
            Vector2 direction = (Vector2)_camera.ScreenToWorldPoint(_player.Input.PointerPosition) - origin;
            if (direction.sqrMagnitude < 0.0001f) return;
            direction.Normalize();

            FindTarget(origin, direction);

            _flyTime = Vector2.Distance(origin, _hookPoint) / hookSpeed;
            _flip.Flip(direction.x);
            SetPhase(HookPhase.Flying);
            SetVisual(true);
        }

        private void FindTarget(Vector2 origin, Vector2 direction)
        {
            float nearest = range;
            _hasHit = false;
            _hookPoint = origin + direction * range;

            // 지형은 조준한 곳에 정확히 건다
            Physics2D.Raycast(origin, direction, _filter, _hits, range);
            foreach (RaycastHit2D hit in _hits)
            {
                if (IsMine(hit) || hit.collider.isTrigger || IsEnemy(hit.collider) || hit.distance >= nearest) continue;

                nearest = hit.distance;
                _hasHit = true;
                _hookPoint = hit.point;
            }

            // 고리와 적은 살짝 빗나가도 걸린다
            Physics2D.CircleCast(origin, aimRadius, direction, _filter, _hits, range);
            foreach (RaycastHit2D hit in _hits)
            {
                if (IsMine(hit) || hit.distance >= nearest) continue;

                if (IsEnemy(hit.collider))
                {
                    if (hit.distance < MinEnemyDistance) continue;
                    Enemy = hit.collider;
                    _hookPoint = hit.point;
                }
                else if (hit.collider.TryGetComponent(out GrapplePoint point))
                {
                    if (hit.distance < MinPointDistance) continue;
                    Enemy = null;
                    _hookPoint = point.transform.position;
                }
                else continue;

                nearest = hit.distance;
                _hasHit = true;
            }
        }

        private bool IsMine(RaycastHit2D hit) => hit.rigidbody == _player.Rb;

        private static bool IsEnemy(Collider2D target)
        {
            HealthModule health = target.GetComponentInParent<HealthModule>();
            return health != null && !health.IsDead;
        }

        #endregion

        private void Fly()
        {
            if (_phaseTime < _flyTime) return;

            bool isEnemyHit = Enemy != null;

            // 적에게 걸리면 키를 떼도 끌려간다
            if (!_hasHit || (!isEnemyHit && !_isHeld))
            {
                Release();
                return;
            }

            _ropeLength = Vector2.Distance(_player.Rb.position, _hookPoint);
            SetPhase(isEnemyHit ? HookPhase.Rush : HookPhase.Swing);
            OnControlStarted?.Invoke();
        }

        private void Swing()
        {
            if (!_isHeld)
            {
                Release();
                return;
            }

            Vector2 toHook = _hookPoint - _player.Rb.position;
            float distance = toHook.magnitude;
            Vector2 direction = distance > 0.001f ? toHook / distance : Vector2.up;
            Vector2 velocity = _player.Rb.linearVelocity;

            velocity += direction * (pullAcceleration * Time.fixedDeltaTime);
            velocity.x += _mover.MoveDirX * swingAcceleration * Time.fixedDeltaTime;

            // 줄은 짧아지기만 한다. 줄보다 멀어지려는 속도는 없앤다
            _ropeLength = Mathf.Min(_ropeLength, distance);
            float outSpeed = -Vector2.Dot(velocity, direction);
            if (distance >= _ropeLength && outSpeed > 0f)
                velocity += direction * outSpeed;

            velocity = Vector2.ClampMagnitude(velocity, maxSpeed);

            bool isArrived = distance < arriveDistance;
            if (isArrived || _mover.HasJumpBuffer)
            {
                _mover.ConsumeJumpBuffer();
                _mover.ResetAirJump();
                _dash.ResetDash();
                velocity.y = Mathf.Max(velocity.y, _mover.JumpPower * releaseJumpMultiplier);
                _player.Rb.linearVelocity = velocity;
                Release();
                return;
            }

            velocity.y -= _mover.Gravity * gravityMultiplier * Time.fixedDeltaTime;
            velocity.y = Mathf.Max(velocity.y, -_mover.MaxFallSpeed);
            _player.Rb.linearVelocity = velocity;
        }

        private void Rush()
        {
            if (!IsEnemyValid())
            {
                Release();
                return;
            }

            Vector2 position = _player.Rb.position;
            Vector2 toEnemy = Enemy.ClosestPoint(position) - position;
            _hookPoint = position + toEnemy;

            if (toEnemy.magnitude < rushArriveDistance || _phaseTime > maxRushTime)
            {
                _player.Rb.linearVelocity = Vector2.zero;
                SetPhase(HookPhase.Hover);
                SetVisual(false);
                return;
            }

            _player.Rb.linearVelocity = toEnemy.normalized * rushSpeed;
            _flip.Flip(toEnemy.x);
        }

        private void Hover()
        {
            _player.Rb.linearVelocity = Vector2.zero;

            bool isMoving = _mover.MoveDirX != 0f && _phaseTime > hoverMoveLockTime;

            // 점프 입력은 남겨 두어 무버가 이어서 점프하게 한다
            if (!IsEnemyValid() || isMoving || _mover.HasJumpBuffer || _phaseTime >= hoverTime)
                Release();
        }

        private bool IsEnemyValid() => Enemy != null && Enemy.isActiveAndEnabled && IsEnemy(Enemy);

        private void SetPhase(HookPhase phase)
        {
            _phase = phase;
            _phaseTime = 0f;
        }

        #region Visual

        private void SetVisual(bool isActive)
        {
            line.enabled = isActive;
            if (hookHead != null)
                hookHead.gameObject.SetActive(isActive);

            if (isActive) DrawRope();
        }

        private void LateUpdate()
        {
            if (line.enabled) DrawRope();
        }

        private void DrawRope()
        {
            Vector2 start = _player.transform.position;
            float progress = _phase == HookPhase.Flying && _flyTime > 0f ? Mathf.Clamp01(_phaseTime / _flyTime) : 1f;
            Vector2 end = Vector2.Lerp(start, _hookPoint, progress);
            Vector2 middle = (start + end) * 0.5f + Vector2.one * ((1f - progress) * ropeBend);

            for (int i = 0; i < LinePointCount; i++)
            {
                float t = i / (LinePointCount - 1f);
                line.SetPosition(i, Vector2.Lerp(Vector2.Lerp(start, middle, t), Vector2.Lerp(middle, end, t), t));
            }

            if (hookHead != null)
                hookHead.position = end;
        }

        #endregion
    }
}
