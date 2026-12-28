using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>머리를 움직이고, 마디들이 앞 마디를 따라가게 한다. 어디로 갈지는 상태가 정한다.</summary>
    public class WormMoveModule : MonoModule
    {
        [Header("Head")]
        [SerializeField] private Rigidbody2D head;
        [SerializeField] private float moveSpeed = 7f;
        [Tooltip("초당 회전 각도. 낮을수록 크게 돈다")]
        [SerializeField] private float turnSpeed = 150f;

        [Header("Wiggle")]
        [SerializeField] private float wiggleAngle = 20f;
        [SerializeField] private float wiggleSpeed = 5f;

        [Header("Body")]
        [SerializeField] private Rigidbody2D bodyPrefab;
        [SerializeField] private Rigidbody2D tailPrefab;
        [SerializeField, Min(1)] private int segmentCount = 16;
        [Tooltip("크기가 1인 마디끼리의 간격")]
        [SerializeField] private float spacing = 0.7f;
        [SerializeField] private float neckScale = 0.9f;
        [SerializeField] private float tailScale = 0.35f;

        public Vector2 HeadPosition => _positions[0];
        public Vector2 HeadDirection => AngleToDirection(_angle);
        public float SpeedMultiplier { get; set; } = 1f;
        public float TurnMultiplier { get; set; } = 1f;
        public float WiggleMultiplier { get; set; } = 1f;

        // 0번은 머리
        private readonly List<Rigidbody2D> _bodies = new();
        private readonly List<Vector2> _positions = new();
        private readonly List<float> _scales = new();

        private float _angle;
        private float _targetAngle;
        private float _wiggleWeight = 1f;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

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
                Rigidbody2D segment = Instantiate(prefab, position, Quaternion.Euler(0f, 0f, _angle), transform);
                segment.transform.localScale = Vector3.one * scale;

                AddBody(segment, position, scale);
            }
        }

        private void AddBody(Rigidbody2D body, Vector2 position, float scale)
        {
            _bodies.Add(body);
            _positions.Add(position);
            _scales.Add(scale);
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

            head.MovePosition(_positions[0]);
            head.MoveRotation(moveAngle);
        }

        private void FollowSegments()
        {
            for (int i = 1; i < _bodies.Count; i++)
            {
                Vector2 toFront = (_positions[i - 1] - _positions[i]).normalized;
                _positions[i] = _positions[i - 1] - toFront * GetGap(_scales[i - 1], _scales[i]);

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
    }
}
