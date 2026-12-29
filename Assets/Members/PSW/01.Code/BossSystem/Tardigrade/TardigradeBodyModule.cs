using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    /// <summary>
    /// 물곰의 몸. 기준점은 발밑이고, 방 바닥을 따라 걷고 뛰어오른다.
    /// 자세(웅크림, 기울기, 뒤집힘, 부풀기)와 다리 여덟 개의 움직임도 여기서 만든다.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class TardigradeBodyModule : MonoModule, IBossArea
    {
        [Tooltip("몸통과 다리를 담은 자식. 몸 한가운데가 기준점")]
        [SerializeField] private Transform pivot;
        [Tooltip("뒤에서 앞 순서. 앞쪽 네 개가 가까운 다리, 뒤쪽 네 개가 먼 다리")]
        [SerializeField] private Transform[] legs;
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
        [Tooltip("서 있을 때 몸 한가운데의 높이")]
        [SerializeField] private float standHeight = 2.3f;
        [Tooltip("뒤집혀 누웠을 때 몸 한가운데의 높이")]
        [SerializeField] private float lieHeight = 1.45f;
        [Tooltip("끝까지 웅크렸을 때 낮아지는 높이")]
        [SerializeField] private float crouchDepth = 0.6f;
        [SerializeField] private float poseSpeed = 12f;
        [Tooltip("한 걸음에 다리가 흔들리는 각도")]
        [SerializeField] private float stepAngle = 20f;
        [Tooltip("뒤집혀서 버둥거리는 각도")]
        [SerializeField] private float wiggleAngle = 28f;

        private const int PairCount = 4;
        private const float BlinkInterval = 0.08f;
        private const float FloorFollowSpeed = 14f;
        private const float FootSpread = 1.5f;

        public Rect MoveArea { get => moveArea; set => moveArea = value; }
        public LayerMask GroundMask => whatIsGround;
        public LayerMask TargetMask => whatIsTarget;
        /// <summary>발밑</summary>
        public Vector2 Position => transform.position;
        public Vector2 Center => pivot.position;
        /// <summary>1이면 오른쪽, -1이면 왼쪽</summary>
        public float Facing { get; private set; } = 1f;
        public bool IsGrounded { get; private set; }

        private Collider2D _collider;
        private SpriteRenderer[] _renderers;
        private Color[] _colors;
        private TardigradeHealthModule _health;

        private Vector2 _airVelocity;
        private float _walkSpeed;
        private float _walkPhase;

        private float _crouch, _crouchGoal;
        private float _tilt, _tiltGoal;
        private float _roll, _rollGoal;
        private float _rollSpeed = 360f;
        private float _scale = 1f, _scaleGoal = 1f;
        private float _shake;
        private float _bump;

        private int _swingPair = -1;
        private float _swingAngle;
        private float _swingStretch;
        private bool _isLimp;

        private Color _warningColor;
        private float _warningEndTime;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _collider = owner.GetComponent<Collider2D>();
            _renderers = pivot.GetComponentsInChildren<SpriteRenderer>();
            _colors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
                _colors[i] = _renderers[i].color;

            _health = owner.GetComponent<TardigradeHealthModule>();
            _health.OnBlocked += HandleBlocked;
            HideMark();
        }

        private void OnDestroy()
        {
            if (_health != null)
                _health.OnBlocked -= HandleBlocked;
        }

        // 많이 맞을수록 크게 휘청여서 곧 뒤집힐 것을 알려 준다
        private void HandleBlocked(float progress) => _bump = Mathf.Lerp(3f, 14f, progress);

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

        /// <summary>0이면 서 있고 1이면 끝까지 웅크린다.</summary>
        public void SetCrouch(float amount) => _crouchGoal = amount;

        /// <summary>양수면 머리를 든다.</summary>
        public void SetTilt(float angle) => _tiltGoal = angle;

        /// <summary>0이면 바로 서고 180이면 뒤집힌다.</summary>
        public void SetRoll(float angle, float duration)
        {
            _rollSpeed = Mathf.Abs(angle - _rollGoal) / Mathf.Max(duration, 0.01f);
            if (_rollSpeed <= 0f) _rollSpeed = 360f;
            _rollGoal = angle;
        }

        public void SetScale(float scale) => _scaleGoal = scale;

        public void SetShake(float amount) => _shake = amount;

        /// <summary>다리 한 쌍(0이 맨 뒤, 3이 맨 앞)을 휘두른다. 각도는 아래가 0, 앞이 90이다.</summary>
        public void SwingLegs(int pair, float angle, float stretch)
        {
            _swingPair = pair;
            _swingAngle = angle;
            _swingStretch = stretch;
        }

        public void ReleaseLegs() => _swingPair = -1;

        public void GoLimp() => _isLimp = true;

        public void Warn(Color color, float duration)
        {
            _warningColor = color;
            _warningEndTime = Time.time + duration;
        }

        public void ShowMark(float x)
        {
            landingMark.enabled = true;
            landingMark.transform.position = new Vector3(ClampX(x), GetFloor(x) + 0.1f, 0f);
        }

        public void HideMark() => landingMark.enabled = false;

        /// <summary>웅크림, 기울기, 다리를 기본으로 돌린다. 뒤집힘과 크기는 그대로 둔다.</summary>
        public void ResetPose()
        {
            _crouchGoal = 0f;
            _tiltGoal = 0f;
            _shake = 0f;
            ReleaseLegs();
        }

        private void Update()
        {
            if (IsGrounded) UpdateWalk();
            else UpdateAir();

            UpdatePose();
            UpdateLegs();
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

        private void UpdatePose()
        {
            float delta = poseSpeed * Time.deltaTime;
            _crouch = Mathf.Lerp(_crouch, _crouchGoal, delta);
            _tilt = Mathf.Lerp(_tilt, _tiltGoal, delta);
            _scale = Mathf.Lerp(_scale, _scaleGoal, delta);
            _bump = Mathf.Lerp(_bump, 0f, delta * 0.5f);
            _roll = Mathf.MoveTowards(_roll, _rollGoal, _rollSpeed * Time.deltaTime);

            float stand = (standHeight - _crouch * crouchDepth) * _scale;
            float height = Mathf.Lerp(stand, lieHeight * _scale, _roll / 180f);
            height += Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.08f * (1f - _roll / 180f);

            float wobble = Mathf.Sin(Time.time * 45f) * _bump;
            pivot.localPosition = new Vector3(Mathf.Sin(Time.time * 55f) * _shake, height, 0f);
            pivot.localRotation = Quaternion.Euler(0f, 0f, (_tilt + _roll) * Facing + wobble);
            pivot.localScale = new Vector3(_scale * Facing, _scale, 1f);
        }

        private void UpdateLegs()
        {
            for (int i = 0; i < legs.Length; i++)
            {
                int pair = i % PairCount;
                bool isFar = i >= PairCount;
                float angle;
                float stretch = 1f;

                if (_isLimp)
                    angle = (pair - 1.5f) * 14f;
                else if (pair == _swingPair)
                {
                    angle = _swingAngle - (isFar ? 12f : 0f);
                    stretch = _swingStretch;
                }
                else if (_rollGoal > 90f)
                    angle = Mathf.Sin(Time.time * 11f + i * 1.7f) * wiggleAngle;
                else if (!IsGrounded)
                    angle = (pair - 1.5f) * 18f;
                else
                    // 물곰처럼 뒤에서 앞으로 물결치듯 걷는다
                    angle = Mathf.Sin(_walkPhase - pair * 1.3f + (isFar ? Mathf.PI : 0f)) * stepAngle * Mathf.Clamp01(Mathf.Abs(_walkSpeed));

                Quaternion goal = Quaternion.Euler(0f, 0f, angle);
                legs[i].localRotation = Quaternion.Slerp(legs[i].localRotation, goal, 20f * Time.deltaTime);
                legs[i].localScale = Vector3.Lerp(legs[i].localScale, new Vector3(1f, stretch - _crouch * 0.3f, 1f), 20f * Time.deltaTime);
            }
        }

        private void UpdateColor()
        {
            bool isBlinkOn = Time.time < _warningEndTime && (int)(Time.time / BlinkInterval) % 2 == 0;
            for (int i = 0; i < _renderers.Length; i++)
                _renderers[i].color = isBlinkOn ? _colors[i] * _warningColor : _colors[i];
        }

        private float ClampX(float x)
        {
            if (!RoomFloor.HasArea(moveArea)) return x;

            float half = Mathf.Max(moveArea.width * 0.5f - halfWidth, 0f);
            return Mathf.Clamp(x, moveArea.center.x - half, moveArea.center.x + half);
        }
    }
}
