using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    /// <summary>
    /// 물곰의 몸. 기준점은 발밑이고, 방 바닥을 따라 걷고 뛰어오른다.
    /// 동작별 그림을 넘기고 크기, 떨림, 휘청임을 더한다. 그림은 왼쪽을 본다.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class TardigradeBodyModule : MonoModule, IBossArea, IBodyMark
    {
        [Tooltip("그림을 담은 자식. 몸 한가운데가 기준점")]
        [SerializeField] private Transform pivot;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private TardigradeAnimationSO clips;
        [Tooltip("도약해서 떨어질 자리")]
        [SerializeField] private SpriteRenderer landingMark;

        [Header("Move")]
        [SerializeField] private float gravity = 40f;
        [Tooltip("벽과 닿는 몸의 반쪽 너비")]
        [SerializeField] private float halfWidth = 3f;
        [SerializeField] private LayerMask whatIsGround;
        [SerializeField] private LayerMask whatIsTarget;
        [Tooltip("월드 좌표. 보스방이 넣어 준다. 크기가 0이면 벽과 바닥을 직접 찾는다")]
        [SerializeField] private Rect moveArea;

        [Header("Pose")]
        [Tooltip("발밑에서 몸 한가운데까지의 높이")]
        [SerializeField] private float centerHeight = 2f;
        [SerializeField] private float poseSpeed = 12f;

        private const float BlinkInterval = 0.08f;
        private const float FloorFollowSpeed = 14f;
        private const float FootSpread = 1.5f;
        private const float AimAlpha = 0.45f;
        // 앞쪽을 들 때 뒷발이 바닥에 파묻히지 않을 만큼 몸을 올린다
        private const float TiltLift = 1f;

        public Rect MoveArea { get => moveArea; set => moveArea = value; }
        public Renderer Mark => landingMark;
        public LayerMask GroundMask => whatIsGround;
        public LayerMask TargetMask => whatIsTarget;
        /// <summary>발밑</summary>
        public Vector2 Position => transform.position;
        public Vector2 Center => pivot.position;
        /// <summary>1이면 오른쪽, -1이면 왼쪽</summary>
        public float Facing { get; private set; } = 1f;
        public bool IsGrounded { get; private set; }
        public bool IsFalling => !IsGrounded && _airVelocity.y <= 0f;

        private Collider2D _collider;
        private Color _baseColor;
        private StaggerModule _stagger;

        private Vector2 _airVelocity;
        private float _walkSpeed;
        private float _walkPhase;

        private TardigradeAnimationSO.Clip _clip;
        private TardigradeClip? _nextClip;
        private float _clipTime;
        private float _frameTime;

        private float _scale = 1f, _scaleGoal = 1f;
        private float _shake;
        private float _bump;
        private float _tilt, _tiltGoal;

        private Vector3 _markPosition;
        private Quaternion _markRotation;

        private Color _warningColor;
        private float _warningEndTime;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _collider = owner.GetComponent<Collider2D>();
            _baseColor = bodyRenderer.color;
            Play(TardigradeClip.Idle);

            _stagger = owner.GetModule<StaggerModule>();
            _stagger.OnChanged += HandleStaggerChanged;
            HideMark();
        }

        private void OnDestroy()
        {
            if (_stagger != null)
                _stagger.OnChanged -= HandleStaggerChanged;
        }

        // 많이 맞을수록 크게 휘청여서 곧 뒤집힐 것을 알려 준다
        private void HandleStaggerChanged(float progress)
        {
            if (progress > 0f) _bump = Mathf.Lerp(3f, 14f, progress);
        }

        /// <summary>duration을 주면 그 시간에 맞춰 그림을 모두 보여 준다. 반복하지 않는 동작은 마지막 그림에서 멈춘다.</summary>
        public void Play(TardigradeClip type, float duration = 0f)
        {
            _clip = clips.Get(type);
            _clipTime = 0f;
            _frameTime = Mathf.Max(duration > 0f ? duration / _clip.frames.Length : _clip.frameTime, 0.01f);
            _nextClip = null;
            bodyRenderer.sprite = _clip.frames[0];
        }

        /// <summary>지금 동작이 끝나면 이어서 보여 줄 동작</summary>
        public void PlayNext(TardigradeClip type) => _nextClip = type;

        public void Face(float targetX)
        {
            if (Mathf.Abs(targetX - Position.x) > 0.2f)
                Facing = Mathf.Sign(targetX - Position.x);
        }

        /// <summary>바닥에서 걷는 속도. 부호가 방향이다. 공중에서는 쓰이지 않는다.</summary>
        public void Walk(float speed) => _walkSpeed = speed;

        public void Stop() => _walkSpeed = 0f;

        public void Launch(Vector2 velocity)
        {
            _airVelocity = velocity;
            IsGrounded = false;
        }

        /// <summary>time초 뒤에 x에 떨어지도록 뛰어오른다.</summary>
        public void LeapTo(float x, float time)
        {
            float height = GetFloor(x) - Position.y;
            Launch(new Vector2((ClampX(x) - Position.x) / time, height / time + gravity * time * 0.5f));
        }

        /// <summary>그 방향으로 더 갈 수 없는지</summary>
        public bool IsAtWall(float direction)
        {
            if (RoomFloor.HasArea(moveArea))
                return Mathf.Abs(ClampX(Position.x + direction * 0.05f) - Position.x) < 0.01f;

            return Physics2D.Raycast(Center, new Vector2(Mathf.Sign(direction), 0f), halfWidth, whatIsGround);
        }

        public float GetFloor(float x) =>
            RoomFloor.GetHeight(moveArea, new Vector2(ClampX(x), Position.y), whatIsGround);

        public void SetHittable(bool isHittable) => _collider.enabled = isHittable;

        public void SetScale(float scale) => _scaleGoal = scale;

        public void SetShake(float amount) => _shake = amount;

        /// <summary>뒷발을 바닥에 붙인 채 앞쪽을 이 각도만큼 든다.</summary>
        public void SetTilt(float angle) => _tiltGoal = angle;

        public void Warn(Color color, float duration)
        {
            _warningColor = color;
            _warningEndTime = Time.time + duration;
        }

        /// <summary>떨어질 자리를 보여 준다. 조준하는 동안에는 흐리고, 자리가 정해지면 진해진다.</summary>
        public void ShowMark(float x, bool isLocked)
        {
            x = ClampX(x);
            float slope = GetFloor(x + FootSpread) - GetFloor(x - FootSpread);
            _markPosition = new Vector3(x, GetFloor(x) + 0.1f, 0f);
            _markRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(slope, FootSpread * 2f) * Mathf.Rad2Deg);

            Color color = landingMark.color;
            color.a = isLocked ? 1f : AimAlpha;
            landingMark.color = color;
            landingMark.enabled = true;
            PlaceMark();
        }

        // 표시는 몸의 자식이라 뛰어오를 때 따라 올라가지 않게 매번 바닥에 다시 놓는다
        private void PlaceMark() => landingMark.transform.SetPositionAndRotation(_markPosition, _markRotation);

        public void HideMark() => landingMark.enabled = false;

        private void Update()
        {
            if (IsGrounded) UpdateWalk();
            else UpdateAir();
            if (landingMark.enabled) PlaceMark();

            UpdateFrame();
            UpdatePose();
            UpdateColor();
        }

        private void UpdateWalk()
        {
            Vector2 position = Position;
            float next = IsAtWall(_walkSpeed) ? position.x : ClampX(position.x + _walkSpeed * Time.deltaTime);
            _walkPhase += (next - position.x) * Facing * 2.2f;

            float floor = GetBodyFloor(next);
            transform.position = new Vector3(next, Mathf.MoveTowards(position.y, floor, FloorFollowSpeed * Time.deltaTime));
        }

        private void UpdateAir()
        {
            _airVelocity.y -= gravity * Time.deltaTime;

            Vector2 position = Position + _airVelocity * Time.deltaTime;
            position.x = ClampX(position.x);

            float floor = GetBodyFloor(position.x);
            if (_airVelocity.y <= 0f && position.y <= floor)
            {
                position.y = floor;
                _airVelocity = Vector2.zero;
                IsGrounded = true;
            }

            transform.position = position;
        }

        // 비탈에서 몸이 갑자기 튀지 않게 앞발, 몸, 뒷발 자리의 평균을 쓴다
        private float GetBodyFloor(float x) => (GetFloor(x - FootSpread) + GetFloor(x) + GetFloor(x + FootSpread)) / 3f;

        private void UpdateFrame()
        {
            _clipTime += Time.deltaTime;

            int index = (int)(_clipTime / _frameTime);
            if (index >= _clip.frames.Length)
            {
                if (_nextClip.HasValue)
                {
                    Play(_nextClip.Value);
                    return;
                }

                index = _clip.isLooping ? index % _clip.frames.Length : _clip.frames.Length - 1;
            }

            bodyRenderer.sprite = _clip.frames[index];
        }

        private void UpdatePose()
        {
            float delta = poseSpeed * Time.deltaTime;
            _scale = Mathf.Lerp(_scale, _scaleGoal, delta);
            _bump = Mathf.Lerp(_bump, 0f, delta * 0.5f);
            // 들 때는 천천히, 내려찍을 때는 빠르게
            _tilt = Mathf.Lerp(_tilt, _tiltGoal, _tiltGoal > _tilt ? delta : delta * 3f);

            // 부풀어도 발밑은 바닥에 붙어 있다
            float height = centerHeight * _scale + Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.08f
                + Mathf.Sin(_tilt * Mathf.Deg2Rad) * TiltLift;
            float wobble = Mathf.Sin(Time.time * 45f) * _bump;
            pivot.localPosition = new Vector3(Mathf.Sin(Time.time * 55f) * _shake, height, 0f);
            pivot.localRotation = Quaternion.Euler(0f, 0f, wobble + _tilt * Facing);
            pivot.localScale = new Vector3(-_scale * Facing, _scale, 1f);
        }

        private void UpdateColor()
        {
            bool isBlinkOn = Time.time < _warningEndTime && (int)(Time.time / BlinkInterval) % 2 == 0;
            bodyRenderer.color = isBlinkOn ? _baseColor * _warningColor : _baseColor;
        }

        private float ClampX(float x)
        {
            if (!RoomFloor.HasArea(moveArea)) return x;

            float half = Mathf.Max(moveArea.width * 0.5f - halfWidth, 0f);
            return Mathf.Clamp(x, moveArea.center.x - half, moveArea.center.x + half);
        }
    }
}
