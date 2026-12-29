using System;
using _LumenLib.ModuleSystem;
using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using Members.PSW._01.Code.PlayerSystem.States;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>걷기, 점프, 중력. 갈고리가 몸을 끄는 동안에는 상태가 이 모듈을 꺼 둔다.</summary>
    public class PlayerMover : MonoModule
    {
        [Header("Move")]
        [SerializeField] private float moveSpeed = 8.5f;
        [SerializeField] private float groundAcceleration = 130f;
        [SerializeField] private float airAcceleration = 85f;
        [Tooltip("갈고리 등으로 이동 속도보다 빨라졌을 때 줄어드는 정도. 낮을수록 관성이 오래 간다")]
        [SerializeField] private float groundOverspeedDrag = 40f;
        [SerializeField] private float airOverspeedDrag = 9f;

        [Header("Jump")]
        [SerializeField] private float jumpPower = 17f;
        [Tooltip("공중에서 더 뛸 수 있는 횟수")]
        [SerializeField] private int airJumpCount = 1;
        [Tooltip("기본 점프에 곱하는 이단 점프 속도. 높이는 이 값의 제곱만큼 달라진다")]
        [SerializeField] private float airJumpMultiplier = 1.08f;
        [Tooltip("발판에서 떨어진 뒤에도 점프할 수 있는 시간")]
        [SerializeField] private float coyoteTime = 0.09f;
        [Tooltip("착지 직전에 누른 점프를 기억하는 시간")]
        [SerializeField] private float jumpBufferTime = 0.13f;

        [Header("Gravity")]
        [SerializeField] private float gravity = 48f;
        [SerializeField] private float maxFallSpeed = 24f;

        [Header("Water")]
        [Tooltip("물속에서 걷는 속도 배율")]
        [SerializeField, Range(0.1f, 1f)] private float waterMoveMultiplier = 0.6f;
        [SerializeField] private float waterMaxFallSpeed = 6f;
        [Tooltip("빠르게 떨어지다 물에 들어왔을 때 줄어드는 정도")]
        [SerializeField] private float waterFallDrag = 220f;

        [Header("Sound")]
        [SerializeField] private SoundClipSO jumpSound;
        [SerializeField] private SoundClipSO airJumpSound;

        private const float SnapMinDistance = 0.02f;
        // 벽을 못 만나도 이 시간이 지나면 풀린다
        private const float MaxPushTime = 3f;
        private const float PushLift = 0.1f;
        private const float PushMinStep = 0.02f;
        private const int PushStuckSteps = 3;

        public event Action OnAirJumped;

        public float MoveDirX { get; private set; }
        public float MoveSpeed => IsInWater ? moveSpeed * waterMoveMultiplier : moveSpeed;
        public float JumpPower => jumpPower;
        public float Gravity => gravity;
        public float MaxFallSpeed => maxFallSpeed;
        /// <summary>물속에서는 걷기와 낙하만 느려진다. 점프, 대시, 갈고리는 그대로다.</summary>
        public bool IsInWater { get; set; }
        public bool IsMoveReversed => Time.time < _reverseEnd;

        private PlayerController _player;
        private GroundChecker _ground;

        private int _airJumpLeft;
        private float _coyoteEnd;
        private float _jumpBufferEnd;
        private bool _wasInAir;
        private float _airVelocityX;
        private float _reverseEnd;
        private float _airMoveLockEnd;

        private float _pushSpeed;
        private float _pushEnd;
        private float _pushLastX;
        private int _pushStuckCount;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _player = owner as PlayerController;
            _ground = owner.GetModule<GroundChecker>();

            _player.Input.OnJump += HandleJump;
        }

        private void OnDestroy()
        {
            if (_player == null) return;
            _player.Input.OnJump -= HandleJump;
        }

        /// <summary>지금부터 duration초 동안 좌우 입력이 반대로 들어간다. 0을 넣으면 바로 풀린다.</summary>
        public void ReverseMove(float duration) => _reverseEnd = Time.time + duration;

        /// <summary>지금부터 duration초 동안 공중에서 좌우 속도를 그대로 둔다. 착지하면 바로 움직일 수 있다.</summary>
        public void LockAirMove(float duration) => _airMoveLockEnd = Time.time + duration;

        /// <summary>
        /// 벽에 막힐 때까지 옆 속도를 그대로 두고 날려 보낸다. 대시와 갈고리는 끊긴다.
        /// 밀리는 동안 좌우 입력은 듣지 않지만, 대시나 갈고리를 새로 쓰면 풀린다.
        /// </summary>
        public void PushToWall(Vector2 velocity)
        {
            if (_player.CurrentState == PlayerState.Dead) return;

            _player.ChangeState(PlayerState.Air);
            // 걷던 중이면 바닥에 다시 붙어 버린다
            _ground.SetWalking(false);
            _player.Rb.position += Vector2.up * PushLift;
            _player.Rb.linearVelocity = velocity;

            _pushSpeed = velocity.x;
            _pushEnd = Time.time + MaxPushTime;
            _pushLastX = _player.Rb.position.x - velocity.x;
            _pushStuckCount = 0;
        }

        public void SetXMove(float dir) => MoveDirX = Mathf.Abs(dir) < 0.01f ? 0f : Mathf.Sign(dir);

        public void AddMoveSpeed(float amount) => moveSpeed += amount;

        public void AddJumpPower(float amount) => jumpPower += amount;

        public void ResetAirJump() => _airJumpLeft = airJumpCount;

        public bool HasJumpBuffer => Time.time < _jumpBufferEnd;

        public bool ConsumeJumpBuffer()
        {
            if (!HasJumpBuffer) return false;
            _jumpBufferEnd = 0f;
            return true;
        }

        private void HandleJump() => _jumpBufferEnd = Time.time + jumpBufferTime;

        // 대시나 갈고리에 넘겨준 뒤에는 바닥에 붙이지 않는다
        private void OnDisable()
        {
            _wasInAir = false;
            _pushSpeed = 0f;
            if (_ground != null) _ground.SetWalking(false);
        }

        private void FixedUpdate()
        {
            Vector2 velocity = _player.Rb.linearVelocity;
            bool isGround = _ground.IsGround;
            UpdatePush();

            if (isGround)
            {
                _coyoteEnd = Time.time + coyoteTime;
                _airMoveLockEnd = 0f;
                ResetAirJump();

                velocity = GetGroundVelocity(velocity);
                SnapToGround();
            }
            else if (Time.time >= _airMoveLockEnd)
            {
                velocity.x = GetMoveVelocity(velocity.x);
            }

            bool isJumped = TryJump(ref velocity);

            if (!isGround || isJumped)
                velocity.y = GetFallVelocity(velocity.y);

            _ground.SetWalking(isGround && !isJumped);
            _wasInAir = !isGround || isJumped;
            _airVelocityX = velocity.x;

            _player.Rb.linearVelocity = velocity;
        }

        // 몇 스텝 동안 나아가지 못하면 벽에 닿은 것이다
        private void UpdatePush()
        {
            if (_pushSpeed == 0f) return;

            float x = _player.Rb.position.x;
            bool isMoved = (x - _pushLastX) * Mathf.Sign(_pushSpeed) > PushMinStep;
            _pushStuckCount = isMoved ? 0 : _pushStuckCount + 1;
            _pushLastX = x;

            if (_pushStuckCount >= PushStuckSteps || Time.time >= _pushEnd)
                _pushSpeed = 0f;
        }

        // 경사를 따라 움직인다. 중력을 주지 않아서 가만히 있어도 미끄러지지 않는다
        private Vector2 GetGroundVelocity(Vector2 velocity)
        {
            Vector2 normal = _ground.Normal;
            Vector2 slope = new Vector2(normal.y, -normal.x);

            // 착지할 때 떨어지던 속도가 경사를 타고 미끄러지는 속도로 바뀌지 않게 한다
            float speed = _wasInAir ? _airVelocityX : Vector2.Dot(velocity, slope);

            return slope * GetMoveVelocity(speed);
        }

        // 경사 끝에서 뜬 만큼 내려 붙인다
        private void SnapToGround()
        {
            if (_ground.Distance > SnapMinDistance)
                _player.Rb.position += Vector2.down * (_ground.Distance - Physics2D.defaultContactOffset);
        }

        private float GetFallVelocity(float y)
        {
            float next = Mathf.Max(y - gravity * Time.fixedDeltaTime, -maxFallSpeed);
            if (!IsInWater || next >= -waterMaxFallSpeed) return next;
            return Mathf.Min(y + waterFallDrag * Time.fixedDeltaTime, -waterMaxFallSpeed);
        }

        private float GetMoveVelocity(float x)
        {
            if (_pushSpeed != 0f) return _pushSpeed;

            bool isGround = _ground.IsGround;
            bool isOverspeed = Mathf.Abs(x) > MoveSpeed + 0.2f;
            bool keepMomentum = MoveDirX == Mathf.Sign(x) || (!isGround && MoveDirX == 0f);

            // 갈고리로 얻은 속도는 바로 자르지 않고 서서히 줄인다
            if (isOverspeed && keepMomentum)
                return Mathf.MoveTowards(x, 0f, (isGround ? groundOverspeedDrag : airOverspeedDrag) * Time.fixedDeltaTime);

            return Mathf.MoveTowards(x, MoveDirX * MoveSpeed,
                (isGround ? groundAcceleration : airAcceleration) * Time.fixedDeltaTime);
        }

        private bool TryJump(ref Vector2 velocity)
        {
            if (!HasJumpBuffer) return false;

            if (Time.time < _coyoteEnd)
            {
                velocity.y = jumpPower;
                PlaySound(jumpSound);
            }
            else if (_airJumpLeft > 0)
            {
                _airJumpLeft--;
                velocity.y = jumpPower * airJumpMultiplier;
                PlaySound(airJumpSound);
                OnAirJumped?.Invoke();
            }
            else return false;

            _jumpBufferEnd = 0f;
            _coyoteEnd = 0f;
            return true;
        }

        private static void PlaySound(SoundClipSO data)
        {
            if (ServiceLocator.TryGet(out SoundManager sound)) sound.Play(data);
        }
    }
}
