using System;
using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using Members.KJS._01.Scripts;
using Members.PSW._01.Code.BossSystem;
using Members.PSW._01.Code.BossSystem.Hydra;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>
    /// 마우스 방향으로 갈고리를 쏜다. 지형과 고리에는 매달려 가속하고, 적(HealthModule)에게 맞으면 순식간에 뚫고 지나가 그 뒤에서 잠깐 멈춘다.
    /// </summary>
    public class GrappleHookModule : MonoModule
    {
        private enum HookPhase
        {
            None, Flying, Swing, Pierce, Hover
        }

        [Header("Fire")]
        [Tooltip("갈고리가 걸리는 레이어 (지형, 고리, 적)")]
        [SerializeField] private LayerMask whatIsTarget;
        [SerializeField] private float range = 17f;
        [SerializeField] private float hookSpeed = 95f;
        [Tooltip("고리와 적에게 적용하는 조준 보정 반지름")]
        [SerializeField] private float aimRadius = 0.35f;
        [SerializeField] private float fireBufferTime = 0.13f;
        [Tooltip("게이지가 가득 찼을 때 쏠 수 있는 횟수. 쏠 때마다 한 칸 줄고, 일반 공격을 맞히거나 땅에 서 있으면 찬다")]
        [SerializeField, Min(1)] private int maxCharge = 5;
        [Tooltip("땅에 서 있을 때 게이지 한 칸이 차는 데 걸리는 시간")]
        [SerializeField, Min(0.1f)] private float groundChargeTime = 2f;

        [Header("Swing")]
        [SerializeField] private float pullAcceleration = 85f;
        [SerializeField] private float swingAcceleration = 22f;
        [SerializeField] private float maxSpeed = 27f;
        [SerializeField] private float gravityMultiplier = 0.45f;
        [SerializeField] private float arriveDistance = 1.3f;
        [Tooltip("도착하거나 점프로 끊을 때 튀어 오르는 속도 (점프 속도 배율)")]
        [SerializeField] private float releaseJumpMultiplier = 0.62f;

        [Header("Enemy")]
        [Tooltip("적을 뚫고 뒤까지 가는 데 걸리는 시간. 거리와 상관없이 같다")]
        [SerializeField] private float pierceTime = 0.07f;
        [Tooltip("뚫고 가는 동안은 계속 무적이고, 도착한 뒤에도 이만큼 이어진다")]
        [SerializeField] private float pierceInvincibleTime = 0.1f;
        [Tooltip("뒤로 이동했을 때 적과 떨어진 거리")]
        [SerializeField] private float behindGap = 0.3f;
        [Tooltip("맞은 곳에서 이 거리 안에서 빈자리를 찾는다")]
        [SerializeField] private float maxBehindDistance = 6f;
        [Tooltip("적 뒤에서 멈춰 있는 시간")]
        [SerializeField] private float hoverTime = 0.4f;
        [Tooltip("멈춘 뒤 이 시간이 지나야 좌우 입력으로 벗어날 수 있다")]
        [SerializeField] private float hoverMoveLockTime = 0.15f;

        [Header("Visual")]
        [SerializeField] private LineRenderer line;
        [SerializeField] private Transform hookHead;
        [SerializeField] private float ropeBend = 0.8f;

        [Header("Sound")]
        [Tooltip("갈고리를 쏠 때 난다")]
        [SerializeField] private SoundClipSO fireSound;

        private const float MinPointDistance = 1f;
        // 이보다 가까이에서 맞히면 맞은 곳이 옆이나 아래일 수 있어 조준한 쪽으로 뚫는다
        private const float CloseEnemyDistance = 0.8f;
        // 적의 그림이 콜라이더 밖으로 나온 길이보다 크게 둔다
        private const float BodyMargin = 1.5f;
        // 보스의 촉수는 콜라이더에서 이만큼까지 뻗는다
        private const float BossReach = 16f;
        private const float SearchStep = 0.1f;
        private const int LinePointCount = 12;

        /// <summary>갈고리가 몸을 움직이기 시작할 때</summary>
        public event Action OnControlStarted;
        /// <summary>갈고리가 스스로 끝났을 때. Cancel로 끊으면 호출되지 않는다</summary>
        public event Action OnControlEnded;
        /// <summary>게이지가 줄거나 찼을 때, 잠기거나 풀렸을 때</summary>
        public event Action OnChargeChanged;

        /// <summary>쓸 수 있는 게이지의 정도 (0~1). 잠겨 있으면 0</summary>
        public float ChargeRatio => IsLocked ? 0f : (float)_charge / maxCharge;
        /// <summary>잠겨서 쏠 수 없는 상태. 게이지는 그대로 남아 있다</summary>
        public bool IsLocked { get; private set; }
        public bool IsControlling => _phase is HookPhase.Swing or HookPhase.Pierce or HookPhase.Hover;
        /// <summary>적을 뚫고 지나가는 중</summary>
        public bool IsPiercing => _phase == HookPhase.Pierce;
        /// <summary>적 뒤에 멈춰 있는 중</summary>
        public bool IsHovering => _phase == HookPhase.Hover;
        /// <summary>갈고리로 맞힌 적. 없으면 null</summary>
        public Collider2D Enemy { get; private set; }

        private PlayerController _player;
        private PlayerMover _mover;
        private PlayerFlip _flip;
        private PlayerDash _dash;
        private GroundChecker _ground;
        private BoxCollider2D _body;
        private PlayerHealthModule _health;
        private PlayerFeedback _feedback;
        private PlayerPierceEffect _pierceEffect;
        private Camera _camera;

        private HookPhase _phase;
        private Vector2 _hookPoint;
        private Vector2 _aimDirection;
        private bool _hasHit;
        private bool _isHeld;
        private float _fireBufferEnd;
        private int _charge;
        private float _groundChargeTimer;
        private float _phaseTime;
        private float _flyTime;
        private float _ropeLength;
        private Vector2 _pierceStart;
        private Vector2 _pierceEnd;
        private float _pierceTimer;
        private LayerMask _excludeLayers;

        private ContactFilter2D _filter;
        private readonly List<RaycastHit2D> _hits = new();
        private readonly List<RaycastHit2D> _wallHits = new();
        private readonly List<Collider2D> _overlaps = new();

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _player = owner as PlayerController;
            _mover = owner.GetModule<PlayerMover>();
            _flip = owner.GetModule<PlayerFlip>();
            _dash = owner.GetModule<PlayerDash>();
            _ground = owner.GetModule<GroundChecker>();
            _body = _player.GetComponent<BoxCollider2D>();
            _health = _player.GetComponent<PlayerHealthModule>();
            _feedback = owner.GetModule<PlayerFeedback>();
            _pierceEffect = owner.GetModule<PlayerPierceEffect>();
            _charge = maxCharge;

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

        public void AddRange(float amount) => range += amount;

        /// <summary>게이지를 한 칸 채운다.</summary>
        public void AddCharge() => SetCharge(_charge + 1);

        /// <summary>게이지를 가득 채운다.</summary>
        public void FillCharge() => SetCharge(maxCharge);

        public void SetLocked(bool value)
        {
            IsLocked = value;
            OnChargeChanged?.Invoke();
        }

        private void SetCharge(int charge)
        {
            _charge = Mathf.Clamp(charge, 0, maxCharge);
            OnChargeChanged?.Invoke();
        }

        /// <summary>피격처럼 밖에서 갈고리를 끊어야 할 때 쓴다.</summary>
        public void Cancel()
        {
            if (IsPiercing) EndPierce(false);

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
            if (Time.time < _fireBufferEnd && !IsLocked && _charge > 0 && !IsPiercing)
            {
                _fireBufferEnd = 0f;
                Release();
                Fire();
            }

            ChargeOnGround();

            _phaseTime += Time.fixedDeltaTime;

            switch (_phase)
            {
                case HookPhase.Flying: Fly(); break;
                case HookPhase.Swing: Swing(); break;
                case HookPhase.Hover: Hover(); break;
            }
        }

        // 적이 없는 곳에서 게이지가 바닥나도 다시 올라갈 수 있게 한다
        private void ChargeOnGround()
        {
            if (IsLocked || _charge >= maxCharge)
            {
                _groundChargeTimer = 0f;
                return;
            }
            if (_phase != HookPhase.None || !_ground.IsGround) return;

            _groundChargeTimer += Time.fixedDeltaTime;
            if (_groundChargeTimer < groundChargeTime) return;

            _groundChargeTimer = 0f;
            AddCharge();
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

            _aimDirection = direction;
            FindTarget(origin, direction);

            _flyTime = Vector2.Distance(origin, _hookPoint) / hookSpeed;
            _flip.Flip(direction.x);
            SetPhase(HookPhase.Flying);
            SetVisual(true);
            SetCharge(_charge - 1);
            if (ServiceLocator.TryGet(out SoundManager sound)) sound.Play(fireSound);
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
                    // 이미 몸이 겹쳐 있으면 등지고 쏠 때는 걸리지 않는다
                    if (hit.distance <= 0f && !IsAhead(hit.collider, origin, direction)) continue;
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

            FindEnemyBody(origin, direction, ref nearest);
            FindBossBody(origin, direction, nearest);
        }

        // 팔이나 꼬리처럼 콜라이더 밖으로 나온 그림에 닿아도 걸린다
        private void FindEnemyBody(Vector2 origin, Vector2 direction, ref float nearest)
        {
            Physics2D.CircleCast(origin, aimRadius + BodyMargin, direction, _filter, _hits, range);
            foreach (RaycastHit2D hit in _hits)
            {
                if (IsMine(hit) || !IsEnemy(hit.collider) || !hit.collider.TryGetComponent(out Enemy enemy)) continue;

                Bounds bounds = hit.collider.bounds;
                float center = Vector2.Dot((Vector2)bounds.center - origin, direction);
                float reach = bounds.extents.magnitude + BodyMargin;
                if (!EnemyBodyShape.TryHit(enemy, origin, direction, aimRadius, Mathf.Max(center - reach, 0f),
                        Mathf.Min(center + reach, nearest), out float distance, out Vector2 point)) continue;
                TryHookBody(hit.collider, origin, direction, distance, point, ref nearest);
            }
        }

        // 보스와 소환물은 콜라이더와 그림의 차이가 커서, 근처에 있으면 그림을 모두 살핀다
        private void FindBossBody(Vector2 origin, Vector2 direction, float nearest)
        {
            Physics2D.OverlapCircle(origin, range + BossReach, _filter, _overlaps);
            foreach (Collider2D target in _overlaps)
            {
                if (target.attachedRigidbody == _player.Rb || IsCutTarget(target) || !target.TryGetComponent(out HealthModule health)
                    || health.IsDead || target.TryGetComponent(out Enemy _)) continue;
                if (!EnemyBodyShape.TryHit(target, origin, direction, aimRadius, nearest,
                        out float distance, out Vector2 point)) continue;

                TryHookBody(target, origin, direction, distance, point, ref nearest);
            }
        }

        private void TryHookBody(Collider2D target, Vector2 origin, Vector2 direction, float distance, Vector2 point,
            ref float nearest)
        {
            if (distance >= nearest || (distance <= 0f && !IsAhead(target, origin, direction))) return;
            // 벽 너머에 있는 적의 그림이 벽을 뚫고 나왔을 수 있다
            Vector2 center = origin + direction * distance;
            if (IsWallBetween(center, target.ClosestPoint(center))) return;

            Enemy = target;
            _hookPoint = point;
            _hasHit = true;
            nearest = distance;
        }

        private static bool IsAhead(Collider2D target, Vector2 origin, Vector2 direction) =>
            Vector2.Dot((Vector2)target.bounds.center - origin, direction) > 0f;

        private bool IsWallBetween(Vector2 start, Vector2 end)
        {
            Physics2D.Linecast(start, end, _filter, _wallHits);
            foreach (RaycastHit2D hit in _wallHits)
            {
                if (!hit.collider.isTrigger && !IsMine(hit) && !IsEnemy(hit.collider)) return true;
            }

            return false;
        }

        private bool IsMine(RaycastHit2D hit) => hit.rigidbody == _player.Rb || IsCutTarget(hit.collider);

        // 히드라가 땅에 박은 촉수는 베기만 할 수 있고, 갈고리는 지나가서 몸에 걸린다
        private static bool IsCutTarget(Collider2D target) => target.GetComponentInParent<HydraTentacle>() != null;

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

            // 적에게 걸리면 키를 떼도 이동한다
            if (!_hasHit || (isEnemyHit ? !IsEnemyValid() : !_isHeld))
            {
                Release();
                return;
            }

            if (isEnemyHit)
            {
                StartPierce();
            }
            else
            {
                _ropeLength = Vector2.Distance(_player.Rb.position, _hookPoint);
                SetPhase(HookPhase.Swing);
            }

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

        #region Enemy

        private void StartPierce()
        {
            // 날아가는 동안 적이 움직였을 수 있다
            _hookPoint = Enemy.ClosestPoint(_hookPoint);
            _player.Rb.linearVelocity = Vector2.zero;

            _pierceStart = _player.Rb.position;
            _feedback.PlayLatch(_hookPoint, GetPierceDirection());

            // 보스가 무너지며 움직이기 전에 도착할 자리부터 구한다
            bool hasSpace = TryFindBehind(out _pierceEnd);
            PierceWeakPoint(hasSpace ? _pierceEnd : _hookPoint);

            if (!hasSpace)
            {
                StartHover();
                return;
            }

            _pierceTimer = 0f;
            SetPhase(HookPhase.Pierce);

            // 적의 몸에 걸리거나 적을 밀지 않고 지나간다
            _excludeLayers = _body.excludeLayers;
            _body.excludeLayers = _excludeLayers | (1 << Enemy.gameObject.layer);
            _health.StartInvincible(pierceInvincibleTime);
            _pierceEffect.Begin(_pierceStart, _pierceEnd);
        }

        // 약점을 드러낸 보스는 뚫리면 무너진다
        private void PierceWeakPoint(Vector2 end)
        {
            StaggerModule stagger = Enemy.GetComponentInParent<StaggerModule>();
            if (stagger == null || !stagger.TryPierce(_pierceStart, _hookPoint, end)) return;

            Vector2 direction = GetPierceDirection();
            _feedback.PlaySplash(_hookPoint, -direction, true);
            _feedback.PlayAmbush(direction);
        }

        // 몇 프레임 만에 끝나서 물리 주기로 움직이면 끊겨 보인다
        private void Update()
        {
            // 꽂힌 순간 게임이 멈춘 동안에는 출발하지 않는다
            if (!IsPiercing || Time.timeScale <= 0f) return;

            // 도착하기 전에 무적이 풀리지 않게 계속 늘린다
            _health.StartInvincible(pierceInvincibleTime);

            _pierceTimer += Time.deltaTime;
            float progress = pierceTime > 0f ? Mathf.Clamp01(_pierceTimer / pierceTime) : 1f;

            SetPosition(Vector2.Lerp(_pierceStart, _pierceEnd, progress));
            _pierceEffect.Move(progress);

            // 꽂힌 곳을 지나치면 줄이 거꾸로 늘어지므로 감춘다
            bool isPassed = Vector2.Dot(_hookPoint - _player.Rb.position, _pierceEnd - _pierceStart) <= 0f;
            if (isPassed) SetVisual(false);

            if (progress < 1f) return;

            EndPierce(true);
            _feedback.PlayArrive((_pierceEnd - _pierceStart).normalized);
            StartHover();
        }

        private void EndPierce(bool isArrived)
        {
            _body.excludeLayers = _excludeLayers;
            _pierceEffect.End(isArrived, _hookPoint);
        }

        private void StartHover()
        {
            _player.Rb.linearVelocity = Vector2.zero;
            _flip.Flip(_hookPoint.x - _player.Rb.position.x);
            SetPhase(HookPhase.Hover);
            SetVisual(false);
        }

        private void SetPosition(Vector2 position)
        {
            _player.Rb.position = position;
            _player.Rb.linearVelocity = Vector2.zero;
            _player.transform.position = new Vector3(position.x, position.y, _player.transform.position.z);
        }

        // 뒤가 벽이나 바닥으로 막혀 있으면 다른 뒤쪽, 위, 앞 순서로 빈자리를 찾는다
        private bool TryFindBehind(out Vector2 position)
        {
            Vector2 direction = GetPierceDirection();
            Vector2 side = direction.x < 0f ? Vector2.left : Vector2.right;
            bool isVertical = Mathf.Abs(direction.y) > Mathf.Abs(direction.x);

            return TryFindSpace(isVertical ? direction : side, out position)
                   || TryFindSpace(isVertical ? side : direction, out position)
                   || TryFindSpace(Vector2.up, out position)
                   || TryFindSpace(-direction, out position);
        }

        private Vector2 GetPierceDirection()
        {
            Vector2 toHook = _hookPoint - _player.Rb.position;
            return toHook.magnitude < CloseEnemyDistance ? _aimDirection : toHook.normalized;
        }

        // 맞은 곳에서 direction으로 나아가며 적의 몸을 벗어난 첫 자리를 찾는다
        private bool TryFindSpace(Vector2 direction, out Vector2 position)
        {
            Vector2 size = _body.size + Vector2.one * (_body.edgeRadius * 2f);

            for (float distance = 0f; distance <= maxBehindDistance; distance += SearchStep)
            {
                Vector2 center = _hookPoint + direction * distance;
                if (IsNearEnemy(center, size)) continue;

                // 낮은 곳을 맞혀도 바닥에 끼지 않게 몸 높이만큼 올려 본다
                for (float height = 0f; height <= size.y; height += SearchStep)
                {
                    position = center + Vector2.up * height;
                    if (IsEmpty(position, size))
                        return true;
                }
            }

            position = default;
            return false;
        }

        private bool IsNearEnemy(Vector2 position, Vector2 size)
        {
            Physics2D.OverlapBox(position, size + Vector2.one * (behindGap * 2f), 0f, _filter, _overlaps);
            return _overlaps.Contains(Enemy);
        }

        private bool IsEmpty(Vector2 position, Vector2 size)
        {
            if (IsNearEnemy(position, size)) return false;

            Physics2D.OverlapBox(position, size, 0f, _filter, _overlaps);
            foreach (Collider2D overlap in _overlaps)
            {
                if (!overlap.isTrigger && overlap.attachedRigidbody != _player.Rb) return false;
            }

            // 벽 너머로는 넘어가지 않는다
            return !IsWallBetween(_hookPoint, position);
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

        #endregion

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
