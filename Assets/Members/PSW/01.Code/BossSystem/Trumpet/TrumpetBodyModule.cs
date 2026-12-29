using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    /// <summary>
    /// 나팔벌레의 몸. 루트가 바닥에 붙은 발이고, 그림은 발을 축으로 기울거나 늘어난다.
    /// 상태는 동작, 방향, 붙을 자리만 정하고 모양은 여기서 만든다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CustomCollider2D))]
    public class TrumpetBodyModule : MonoModule, IBossArea
    {
        [Header("Shape")]
        [Tooltip("왼쪽을 보는 그림. 발이 원점")]
        [SerializeField] private SpriteRenderer visual;
        [Tooltip("오른쪽(+X)이 입 방향")]
        [SerializeField] private Transform mouth;
        [SerializeField] private TrumpetAnimationSO clips;
        [SerializeField] private float size = 1f;
        [Tooltip("다 편 몸의 높이. 붙을 자리에 공간이 있는지 볼 때 쓴다")]
        [SerializeField] private float length = 6f;

        [Header("Aim")]
        [Tooltip("초당 휘는 각도")]
        [SerializeField] private float turnSpeed = 140f;
        [Tooltip("반대편으로 돌아볼 때 빨라지는 배율")]
        [SerializeField] private float turnAroundMultiplier = 4f;
        [SerializeField, Range(0f, 150f)] private float maxBend = 125f;
        [SerializeField] private float swayAngle = 2f;
        [SerializeField] private float swaySpeed = 2f;

        [Header("Swim")]
        [SerializeField] private float swimSpeed = 13f;
        [SerializeField] private LayerMask whatIsGround;
        [Tooltip("켜면 벽과 천장에도 붙는다")]
        [SerializeField] private bool canUseWalls;
        [Tooltip("자리를 옮길 때 플레이어와 최소한 이만큼 떨어진다")]
        [SerializeField] private float minTargetDistance = 5f;
        [Tooltip("월드 좌표. 크기가 0이면 지금 자리 주변에서 찾는다")]
        [SerializeField] private Rect moveArea;

        private const int SearchCount = 40;
        private const float SearchRange = 14f;
        // 더 기울면 머리가 바닥에 묻힌다
        private const float MaxTilt = 85f;
        private const float LeanSpeed = 8f;
        private const float StemRadius = 0.25f;
        private const float FadedAlpha = 0.45f;

        public Rect MoveArea { get => moveArea; set => moveArea = value; }
        public float Length => length * size;
        /// <summary>가장 큰 나팔벌레가 1</summary>
        public float Size => size;
        public Vector2 FootPosition => transform.position;
        public Vector2 MouthPosition => mouth.position;
        public Vector2 MouthDirection => mouth.right;
        public float TurnMultiplier { get; set; } = 1f;
        public float SwayMultiplier { get; set; } = 1f;
        public bool IsSwimming { get; private set; }

        private readonly PhysicsShapeGroup2D _shapes = new();

        private RageModule _rage;
        private Rigidbody2D _rigid;
        private CustomCollider2D _collider;

        private float _stretch = 1f;
        private float _targetStretch = 1f;
        private float _stretchSpeed = 3f;
        private float _bend;
        private float _targetBend;
        private float _lean;

        private Vector2 _swimStart;
        private Vector2 _swimEnd;
        private float _swimStartAngle;
        private float _swimEndAngle;
        private float _swimTime;
        private float _swimDuration;

        private TrumpetAnimationSO.Clip _clip;
        private TrumpetClip? _nextClip;
        private float _nextDuration;
        private float _clipTime;
        private float _frameTime;
        private int _frameIndex;
        private bool _isFacingRight;
        private bool _isStraight;

        private float RageSpeed => _rage != null ? _rage.Speed : 1f;

        private TrumpetAnimationSO.Frame Frame => _clip.frames[_frameIndex];

        // 움츠리면 굵어지고 늘어나면 가늘어진다
        private Vector2 Scale => size * new Vector2(1f / Mathf.Sqrt(_stretch), _stretch);

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _rage = owner.GetModule<RageModule>();
            _rigid = GetComponent<Rigidbody2D>();
            _collider = GetComponent<CustomCollider2D>();
            Play(TrumpetClip.Idle);
            _lean = _clip.lean;
        }

        /// <summary>동작을 바꾼다. duration을 주면 그 시간에 맞춰 한 번 보여 준다.</summary>
        public void Play(TrumpetClip type, float duration = 0f)
        {
            _clip = clips.Get(type);
            _clipTime = 0f;
            _frameIndex = 0;
            _frameTime = Mathf.Max(duration > 0f ? duration / _clip.frames.Length : _clip.frameTime, 0.01f);
            _nextClip = null;

            // 바로 이어서 쏘는 공격이 새 그림의 입 위치를 쓰게 한다
            UpdateShape();
        }

        /// <summary>지금 동작이 끝나면 이어서 보여 줄 동작. Play 다음에 부른다.</summary>
        public void PlayNext(TrumpetClip type, float duration = 0f)
        {
            _nextClip = type;
            _nextDuration = duration;
        }

        /// <summary>몸 길이를 바꾼다. 1이 평소 길이</summary>
        public void SetStretch(float stretch, float speed)
        {
            _targetStretch = Mathf.Max(stretch, 0.1f);
            _stretchSpeed = speed;
        }

        /// <summary>켜면 입이 아니라 발에서부터 대상을 겨눈다. 몸을 통째로 뻗을 때 쓴다.</summary>
        public void SetStraight(bool isStraight) => _isStraight = isStraight;

        /// <summary>무적인 동안 몸을 흐리게 보여 준다.</summary>
        public void SetFaded(bool isFaded)
        {
            Color color = visual.color;
            color.a = isFaded ? FadedAlpha : 1f;
            visual.color = color;
        }

        /// <summary>이 점을 바라보게 서서히 휜다.</summary>
        public void AimAt(Vector2 point) => Aim(point - (_isStraight ? FootPosition : MouthPosition));

        public void Aim(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f)
                _targetBend = Mathf.Clamp(Vector2.SignedAngle(transform.up, direction), -maxBend, maxBend);
        }

        public void AimUp() => _targetBend = 0f;

        /// <summary>발(0)과 입(1) 사이의 점</summary>
        public Vector2 GetPoint(float t) => Vector2.Lerp(FootPosition, MouthPosition, t);

        /// <summary>늘어나지 않았을 때 발에서 입까지의 거리</summary>
        public float GetReach(TrumpetClip type) => clips.Get(type).frames[0].mouth.magnitude * size;

        private void Update()
        {
            _stretch = Mathf.MoveTowards(_stretch, _targetStretch, _stretchSpeed * Time.deltaTime);
            _lean = Mathf.MoveTowards(_lean, _clip.lean, LeanSpeed * Time.deltaTime);
            _bend = Mathf.MoveTowards(_bend, _targetBend, GetTurnSpeed() * Time.deltaTime);

            UpdateClip();
            UpdateShape();
        }

        // 반대편으로 넘어간 대상 쪽으로는 빨리 돌아본다
        private float GetTurnSpeed() =>
            turnSpeed * RageSpeed * TurnMultiplier * (_bend * _targetBend < 0f ? turnAroundMultiplier : 1f);

        private void FixedUpdate()
        {
            if (IsSwimming)
                Swim();

            UpdateCollider();
        }

        #region Shape

        private void UpdateClip()
        {
            _clipTime += Time.deltaTime;
            int index = (int)(_clipTime / _frameTime);

            if (index >= _clip.frames.Length && _nextClip != null)
            {
                Play(_nextClip.Value, _nextDuration);
                return;
            }

            _frameIndex = _clip.isLooping
                ? index % _clip.frames.Length
                : Mathf.Min(index, _clip.frames.Length - 1);
        }

        private void UpdateShape()
        {
            // 정면 근처에서 좌우가 깜빡이지 않게 조금 넘어간 뒤에 돌아본다
            if (Mathf.Abs(_bend) > 5f)
                _isFacingRight = _bend < 0f;

            float sway = Mathf.Sin(Time.time * swaySpeed) * swayAngle * SwayMultiplier;
            float tilt = Mathf.Clamp(_bend * _lean + sway, -MaxTilt, MaxTilt);
            Vector2 scale = Scale;

            visual.sprite = Frame.sprite;
            visual.flipX = _isFacingRight;
            visual.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            visual.transform.localScale = new Vector3(scale.x, scale.y, 1f);

            mouth.localPosition = ToBody(Frame.mouth);
            mouth.localRotation = Quaternion.Euler(0f, 0f, _bend + 90f);
        }

        // 왼쪽을 보는 그림의 좌표를 지금 모양에 맞춰 루트 기준으로 바꾼다
        private Vector2 ToBody(Vector2 point)
        {
            if (_isFacingRight)
                point.x = -point.x;

            return visual.transform.localRotation * Vector2.Scale(point, Scale);
        }

        private void UpdateCollider()
        {
            Vector2 scale = Scale;
            float thickness = Mathf.Min(scale.x, scale.y);
            Vector2 start = ToBody(Frame.bellStart);
            Vector2 end = ToBody(Frame.bellEnd);
            float stem = Mathf.Max(StemRadius * thickness, 0.05f);

            _shapes.Clear();
            _shapes.AddCapsule(Vector2.up * stem, (start + end) * 0.5f, stem);
            _shapes.AddCapsule(start, end, Mathf.Max(Frame.bellRadius * thickness, 0.05f));

            _collider.SetCustomShapes(_shapes);
        }

        #endregion

        #region Swim

        /// <summary>붙을 자리를 찾아 헤엄치기 시작한다. 자리가 없으면 false.</summary>
        public bool TrySwim(Vector2? target)
        {
            if (!TryFindSurface(target, out Vector2 point, out Vector2 normal))
                return false;

            _swimStart = transform.position;
            _swimEnd = point;
            _swimStartAngle = transform.eulerAngles.z;
            _swimEndAngle = Vector2.SignedAngle(Vector2.up, normal);
            _swimTime = 0f;
            _swimDuration = Mathf.Max(Vector2.Distance(_swimStart, _swimEnd) / (swimSpeed * RageSpeed), 0.3f);
            IsSwimming = true;
            return true;
        }

        public void StopSwim() => IsSwimming = false;

        private void Swim()
        {
            _swimTime += Time.fixedDeltaTime;
            float progress = Mathf.Clamp01(_swimTime / _swimDuration);
            float eased = Mathf.SmoothStep(0f, 1f, progress);

            // 옆으로 물결치며 나아가고, 도착할 때는 자리에 정확히 붙는다
            Vector2 side = Vector2.Perpendicular((_swimEnd - _swimStart).normalized);
            Vector2 wave = side * (Mathf.Sin(progress * Mathf.PI * 3f) * Mathf.Sin(progress * Mathf.PI) * 0.8f);

            _rigid.MovePosition(Vector2.Lerp(_swimStart, _swimEnd, eased) + wave);
            _rigid.MoveRotation(Mathf.LerpAngle(_swimStartAngle, _swimEndAngle, eased));

            if (progress >= 1f)
                IsSwimming = false;
        }

        private bool TryFindSurface(Vector2? target, out Vector2 point, out Vector2 normal)
        {
            bool hasFallback = false;
            point = default;
            normal = Vector2.up;

            for (int i = 0; i < SearchCount; i++)
            {
                // 벽에 붙을 수 있어도 절반은 바닥을 고른다
                Vector2 direction = !canUseWalls || Random.value < 0.5f
                    ? Vector2.down
                    : Random.Range(0, 3) switch { 0 => Vector2.up, 1 => Vector2.left, _ => Vector2.right };

                RaycastHit2D hit = Physics2D.Raycast(GetSearchOrigin(), direction, 100f, whatIsGround);

                // 거리가 0이면 땅속에서 쏜 것이고, 수직이 아니면 모서리다
                if (!hit || hit.distance < 0.1f || Vector2.Dot(hit.normal, -direction) < 0.95f) continue;
                if (!HasSpace(hit.point, hit.normal)) continue;

                bool isFar = Vector2.Distance(hit.point, transform.position) > 3f
                             && (target == null || Vector2.Distance(hit.point, target.Value) >= minTargetDistance)
                             && !IsOccupied(hit.point);
                if (!isFar && hasFallback) continue;

                point = hit.point;
                normal = hit.normal;
                hasFallback = true;
                if (isFar) return true;
            }

            return hasFallback;
        }

        // 분열한 짝이 이미 붙어 있는 자리는 피한다
        private bool IsOccupied(Vector2 point)
        {
            using var _ = OverlapQuery.Circle(point, 3f * size, 1 << gameObject.layer, out List<Collider2D> hits);
            foreach (Collider2D hit in hits)
            {
                if (hit.attachedRigidbody != _rigid) return true;
            }

            return false;
        }

        private Vector2 GetSearchOrigin()
        {
            if (moveArea.width > 0f && moveArea.height > 0f)
            {
                return new Vector2(Random.Range(moveArea.xMin + 1f, moveArea.xMax - 1f),
                    Random.Range(moveArea.yMin + 1f, moveArea.yMax - 1f));
            }

            // 방 크기를 모르면 벽 너머로 넘어가지 않게 지금 자리에서 옆으로 훑는다
            Vector2 start = GetPoint(0.5f);
            Vector2 side = Random.value < 0.5f ? Vector2.left : Vector2.right;
            float distance = Random.Range(0f, SearchRange);
            RaycastHit2D wall = Physics2D.Raycast(start, side, distance + 1f, whatIsGround);
            return start + side * (wall ? Mathf.Max(wall.distance - 1f, 0f) : distance);
        }

        // 몸을 다 뻗을 수 있는 자리인지 확인한다
        private bool HasSpace(Vector2 point, Vector2 normal) =>
            !Physics2D.CircleCast(point + normal * (size + 0.2f), size, normal, Length, whatIsGround);

        #endregion
    }
}
