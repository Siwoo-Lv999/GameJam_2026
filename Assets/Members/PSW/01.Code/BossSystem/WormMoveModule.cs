using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>머리를 움직이고, 마디들이 앞 마디를 따라가게 한다. 어디로 갈지는 상태가 정한다.</summary>
    public class WormMoveModule : MonoModule, IBossArea
    {
        [Header("Head")]
        [SerializeField] private Rigidbody2D head;
        [SerializeField] private float moveSpeed = 7f;
        [Tooltip("초당 회전 각도. 낮을수록 크게 돈다")]
        [SerializeField] private float turnSpeed = 150f;

        [Header("Wiggle")]
        [SerializeField] private float wiggleAngle = 20f;
        [SerializeField] private float wiggleSpeed = 5f;

        [Header("Area")]
        [Tooltip("월드 좌표. 보스가 이 안에서만 움직인다. 크기가 0이면 제한 없음")]
        [SerializeField] private Rect moveArea;

        [Header("Body")]
        [SerializeField] private Rigidbody2D bodyPrefab;
        [SerializeField] private Rigidbody2D tailPrefab;
        [SerializeField, Min(1)] private int segmentCount = 16;
        [Tooltip("크기가 1인 마디끼리의 간격")]
        [SerializeField] private float spacing = 0.7f;
        [SerializeField] private float neckScale = 0.9f;
        [SerializeField] private float tailScale = 0.35f;

        /// <summary>0번은 머리, 뒤로 갈수록 꼬리</summary>
        public IReadOnlyList<Rigidbody2D> Bodies => _bodies;
        public IReadOnlyList<Vector2> Positions => _positions;
        /// <summary>월드 크기. 마디 프리팹의 CircleCollider2D 반지름을 따른다.</summary>
        public IReadOnlyList<float> Radiuses => _radiuses;
        public Rect MoveArea { get => moveArea; set => moveArea = value; }
        public Vector2 HeadPosition => _positions[0];
        public Vector2 HeadDirection => AngleToDirection(_angle);
        public float SpeedMultiplier { get; set; } = 1f;
        public float TurnMultiplier { get; set; } = 1f;
        public float WiggleMultiplier { get; set; } = 1f;

        // 0번은 머리
        private readonly List<Rigidbody2D> _bodies = new();
        private readonly List<Vector2> _positions = new();
        private readonly List<float> _scales = new();
        private readonly List<float> _radiuses = new();

        private const float DepthStep = 0.01f;

        private Vector3 _headPosition;
        private Quaternion _headRotation;
        private float _angle;
        private float _targetAngle;
        private float _wiggleWeight = 1f;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _headPosition = head.transform.localPosition;
            _headRotation = head.transform.localRotation;
            _angle = _targetAngle = head.transform.eulerAngles.z;
            AddBody(head, head.transform.position, head.transform.localScale.x);
            CreateSegments();
        }

        private void CreateSegments()
        {
            Vector2 back = -HeadDirection;

            for (int i = 1; i <= segmentCount; i++)
            {
                float scale = Mathf.Lerp(neckScale, tailScale, (float)i / segmentCount);
                Vector2 position = _positions[i - 1] + back * GetGap(_scales[i - 1], scale);

                Rigidbody2D prefab = i == segmentCount ? tailPrefab : bodyPrefab;
                // 앞 마디가 뒤 마디를 덮어 그리게 뒤로 갈수록 카메라에서 멀리 둔다
                Vector3 spawnPosition = new(position.x, position.y, head.transform.position.z + i * DepthStep);
                Rigidbody2D segment = Instantiate(prefab, spawnPosition, Quaternion.Euler(0f, 0f, _angle), transform);
                segment.transform.localScale = Vector3.one * scale;

                AddBody(segment, position, scale);
            }
        }

        /// <summary>머리를 루트의 처음 자리로 되돌리고 마디를 그 뒤로 곧게 편다. 풀에서 다시 꺼낼 때 쓴다.</summary>
        public void ResetBody()
        {
            SpeedMultiplier = TurnMultiplier = WiggleMultiplier = 1f;
            _wiggleWeight = 1f;

            head.transform.SetLocalPositionAndRotation(_headPosition, _headRotation);
            _angle = _targetAngle = head.transform.eulerAngles.z;
            _positions[0] = head.transform.position;

            Vector2 back = -HeadDirection;
            for (int i = 1; i < _bodies.Count; i++)
            {
                _positions[i] = _positions[i - 1] + back * GetGap(_scales[i - 1], _scales[i]);

                Transform segment = _bodies[i].transform;
                Vector3 position = new(_positions[i].x, _positions[i].y, segment.position.z);
                segment.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, _angle));
            }
        }

        private void AddBody(Rigidbody2D body, Vector2 position, float scale)
        {
            _bodies.Add(body);
            _positions.Add(position);
            _scales.Add(scale);
            _radiuses.Add(body.GetComponent<CircleCollider2D>().radius * body.transform.lossyScale.x);
        }

        /// <summary>이 방향으로 서서히 머리를 돌린다.</summary>
        public void SetDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f)
                _targetAngle = DirectionToAngle(direction);
        }

        private void FixedUpdate()
        {
            MoveHead();
            FollowSegments();
        }

        private void MoveHead()
        {
            _angle = Mathf.MoveTowardsAngle(_angle, _targetAngle, turnSpeed * TurnMultiplier * Time.fixedDeltaTime);
            _wiggleWeight = Mathf.MoveTowards(_wiggleWeight, WiggleMultiplier, 5f * Time.fixedDeltaTime);

            float speed = moveSpeed * SpeedMultiplier;
            float moveAngle = _angle + Mathf.Sin(Time.time * wiggleSpeed) * wiggleAngle * _wiggleWeight;
            _positions[0] += AngleToDirection(moveAngle) * (speed * Time.fixedDeltaTime);
            BounceHead();

            head.MovePosition(_positions[0]);
            head.MoveRotation(moveAngle);
        }

        private Vector2 ClampToArea(Vector2 position, float radius)
        {
            if (moveArea.width <= 0f || moveArea.height <= 0f) return position;

            Vector2 margin = Vector2.one * radius;
            return Vector2.Max(moveArea.min + margin, Vector2.Min(moveArea.max - margin, position));
        }

        private void BounceHead()
        {
            Vector2 inside = ClampToArea(_positions[0], _radiuses[0]);
            Vector2 push = inside - _positions[0];
            if (push == Vector2.zero) return;

            _positions[0] = inside;

            // 벽에 계속 머리를 박고 있지 않게 방 안쪽으로 방향을 튼다
            Vector2 direction = AngleToDirection(_targetAngle);
            if (push.x != 0f) direction.x = Mathf.Sign(push.x) * Mathf.Abs(direction.x);
            if (push.y != 0f) direction.y = Mathf.Sign(push.y) * Mathf.Abs(direction.y);
            SetDirection(direction);
        }

        private void FollowSegments()
        {
            for (int i = 1; i < _bodies.Count; i++)
            {
                Vector2 toFront = (_positions[i - 1] - _positions[i]).normalized;
                Vector2 position = _positions[i - 1] - toFront * GetGap(_scales[i - 1], _scales[i]);

                // 머리가 급하게 돌면 마디가 뒤로 밀려나므로 마디도 막는다
                _positions[i] = ClampToArea(position, _radiuses[i]);

                _bodies[i].MovePosition(_positions[i]);
                _bodies[i].MoveRotation(DirectionToAngle(toFront));
            }
        }

        private float GetGap(float frontScale, float backScale) => spacing * (frontScale + backScale) * 0.5f;

        private static Vector2 AngleToDirection(float angle)
        {
            float rad = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }

        private static float DirectionToAngle(Vector2 direction) =>
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(moveArea.center, moveArea.size);
        }
    }
}
