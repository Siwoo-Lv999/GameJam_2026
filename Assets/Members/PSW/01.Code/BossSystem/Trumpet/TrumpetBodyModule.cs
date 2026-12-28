using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    /// <summary>
    /// 나팔벌레의 몸. 루트가 바닥에 붙은 발이고, 줄기는 발에서 머리까지 곡선으로 휜다.
    /// 상태는 길이, 방향, 붙을 자리만 정하고 모양은 여기서 만든다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CustomCollider2D))]
    public class TrumpetBodyModule : MonoModule, IBossArea
    {
        [Header("Shape")]
        [SerializeField] private LineRenderer outline;
        [SerializeField] private LineRenderer fill;
        [Tooltip("오른쪽(+X)이 입 방향. 원점이 줄기와 이어지는 곳")]
        [SerializeField] private Transform head;
        [SerializeField] private Transform mouth;
        [SerializeField] private Transform[] beads;
        [SerializeField] private float size = 1f;
        [SerializeField] private float length = 5f;

        [Header("Aim")]
        [Tooltip("초당 휘는 각도")]
        [SerializeField] private float turnSpeed = 140f;
        [SerializeField, Range(0f, 120f)] private float maxBend = 85f;
        [SerializeField] private float swayAngle = 6f;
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

        private const int PointCount = 16;
        private const int ColliderCount = 6;
        private const int SearchCount = 40;
        private const float SearchRange = 14f;
        private const float DefaultStem = 0.5f;

        public Rect MoveArea { get => moveArea; set => moveArea = value; }
        public float Length => length * size;
        public Vector2 FootPosition => transform.position;
        public Vector2 HeadPosition => head.position;
        public Vector2 MouthPosition => mouth.position;
        public Vector2 MouthDirection => mouth.right;
        public float TurnMultiplier { get; set; } = 1f;
        public float SwayMultiplier { get; set; } = 1f;
        public bool IsSwimming { get; private set; }

        private readonly PhysicsShapeGroup2D _shapes = new();
        private readonly Vector3[] _points = new Vector3[PointCount];

        private Rigidbody2D _rigid;
        private CustomCollider2D _collider;

        private float _stretch = 1f;
        private float _targetStretch = 1f;
        private float _stretchSpeed = 3f;
        private float _bend;
        private float _targetBend;
        private float _stem = DefaultStem;
        private float _targetStem = DefaultStem;
        private float _vanish = 1f;

        private Vector2 _swimStart;
        private Vector2 _swimEnd;
        private float _swimStartAngle;
        private float _swimEndAngle;
        private float _swimTime;
        private float _swimDuration;

        private Vector2 _middle;
        private Vector2 _end;

        // 움츠리면 굵어지고 늘어나면 가늘어진다
        private float Thickness => size * _vanish * Mathf.Clamp(1f / Mathf.Sqrt(_stretch), 0.8f, 1.4f);

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _rigid = GetComponent<Rigidbody2D>();
            _collider = GetComponent<CustomCollider2D>();
            outline.positionCount = fill.positionCount = PointCount;
            UpdateShape();
        }

        /// <summary>몸 길이를 바꾼다. 1이 평소 길이</summary>
        public void SetStretch(float stretch, float speed)
        {
            _targetStretch = Mathf.Max(stretch, 0.1f);
            _stretchSpeed = speed;
        }

        /// <summary>켜면 줄기가 휘지 않고 발에서부터 곧게 뻗는다.</summary>
        public void SetStraight(bool isStraight) => _targetStem = isStraight ? 0.12f : DefaultStem;

        /// <summary>이 점을 바라보게 서서히 휜다.</summary>
        public void AimAt(Vector2 point) => Aim(point - (Vector2)transform.TransformPoint(_middle));

        public void Aim(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f)
                _targetBend = Mathf.Clamp(Vector2.SignedAngle(transform.up, direction), -maxBend, maxBend);
        }

        public void AimUp() => _targetBend = 0f;

        /// <summary>사라질 때 쓴다. 1이면 원래 크기, 0이면 안 보인다.</summary>
        public void SetVanish(float scale) => _vanish = Mathf.Clamp01(scale);

        public Vector2 GetPoint(float t) => transform.TransformPoint(Evaluate(t));

        private void Update()
        {
            _stretch = Mathf.MoveTowards(_stretch, _targetStretch, _stretchSpeed * Time.deltaTime);
            _stem = Mathf.MoveTowards(_stem, _targetStem, 3f * Time.deltaTime);
            _bend = Mathf.MoveTowards(_bend, _targetBend, turnSpeed * TurnMultiplier * Time.deltaTime);

            UpdateShape();
        }

        private void FixedUpdate()
        {
            if (IsSwimming)
                Swim();

            UpdateCollider();
        }

        #region Shape

        private void UpdateShape()
        {
            float bend = _bend + Mathf.Sin(Time.time * swaySpeed) * swayAngle * SwayMultiplier;
            float rad = bend * Mathf.Deg2Rad;
            Vector2 direction = new(-Mathf.Sin(rad), Mathf.Cos(rad));
            float current = Length * _stretch * _vanish;

            _middle = Vector2.up * (current * _stem);
            _end = _middle + direction * (current * (1f - _stem));

            for (int i = 0; i < PointCount; i++)
                _points[i] = Evaluate(i / (PointCount - 1f));

            outline.SetPositions(_points);
            fill.SetPositions(_points);
            outline.widthMultiplier = fill.widthMultiplier = Thickness;

            head.localPosition = _end;
            head.localRotation = Quaternion.Euler(0f, 0f, bend + 90f);
            head.localScale = new Vector3(Thickness, Thickness, 1f);

            for (int i = 0; i < beads.Length; i++)
            {
                float t = Mathf.Lerp(0.3f, 0.9f, beads.Length > 1 ? i / (beads.Length - 1f) : 0f);
                float scale = GetWidth(t);
                beads[i].localPosition = Evaluate(t);
                beads[i].localScale = new Vector3(scale, scale, 1f);
            }
        }

        private Vector2 Evaluate(float t) =>
            Vector2.Lerp(Vector2.Lerp(Vector2.zero, _middle, t), Vector2.Lerp(_middle, _end, t), t);

        private float GetWidth(float t) => fill.widthCurve.Evaluate(t) * Thickness;

        private void UpdateCollider()
        {
            _shapes.Clear();

            for (int i = 1; i <= ColliderCount; i++)
            {
                float t = (float)i / ColliderCount;
                _shapes.AddCircle(Evaluate(t), Mathf.Max(GetWidth(t) * 0.5f, 0.05f));
            }

            Vector2 bell = transform.InverseTransformPoint(Vector2.Lerp(head.position, mouth.position, 0.75f));
            _shapes.AddCircle(bell, Mathf.Max(1.15f * Thickness, 0.05f));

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
            _swimDuration = Mathf.Max(Vector2.Distance(_swimStart, _swimEnd) / swimSpeed, 0.3f);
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
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(point, 3f * size, 1 << gameObject.layer))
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
