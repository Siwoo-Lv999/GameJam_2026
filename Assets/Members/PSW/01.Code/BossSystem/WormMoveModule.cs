using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.BossSystem.Tardigrade;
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

        [Header("Limp")]
        [Tooltip("힘이 빠졌을 때 몸이 내려앉는 바닥. 파고들 벽을 찾을 때도 쓴다")]
        [SerializeField] private LayerMask whatIsGround;
        [SerializeField] private float limpGravity = 40f;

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
        /// <summary>상태와 상관없이 계속 곱하는 속도. 도는 크기가 커지지 않게 회전도 함께 빨라진다</summary>
        public float SpeedScale { get; set; } = 1f;
        public float TurnMultiplier { get; set; } = 1f;
        public float WiggleMultiplier { get; set; } = 1f;
        /// <summary>힘이 빠져서 머리가 바닥에 닿았는지</summary>
        public bool IsHeadLanded { get; private set; }
        public float Speed => moveSpeed * SpeedScale * SpeedMultiplier;
        public bool HasArea => RoomFloor.HasArea(moveArea);
        /// <summary>아직 벽에서 다 나오지 못한 마디가 있는지</summary>
        public bool IsBuried => _isBuried.Contains(true);

        // 0번은 머리
        private readonly List<Rigidbody2D> _bodies = new();
        private readonly List<Vector2> _positions = new();
        private readonly List<float> _scales = new();
        private readonly List<float> _radiuses = new();
        private readonly List<SpriteRenderer> _renderers = new();
        private readonly List<int> _orders = new();
        private readonly List<bool> _isBuried = new();

        private const float DepthStep = 0.01f;
        private const float MaxFallSpeed = 30f;
        // 곧추선 몸이 한쪽으로 쓰러지게 미는 속도
        private const float ToppleSpeed = 5f;
        private const float LimpTurnSpeed = 240f;
        // 꼬리가 옆으로 이만큼 나와 있으면 그쪽으로 눕는다
        private const float LimpSideDistance = 2f;
        // 벽 타일보다 뒤에 그려서 벽 속에 들어간 부분이 가려지게 한다
        private const int BuriedOrder = -8;
        private const float SurfaceStep = 0.25f;

        private Vector3 _headPosition;
        private Quaternion _headRotation;
        private float _angle;
        private float _targetAngle;
        private float _wiggleWeight = 1f;
        private bool _isBurrowing;
        private bool _isLimp;
        // 힘이 빠진 몸이 머리에서 뻗어 눕는 쪽. 1이면 오른쪽
        private float _limpSide;
        private float[] _fallSpeeds;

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
            StraightenBody(head.transform.position, head.transform.eulerAngles.z);
        }

        /// <summary>몸을 통째로 옮긴다. 머리를 position에 두고 마디를 그 뒤로 곧게 편다.</summary>
        public void Teleport(Vector2 position, Vector2 direction)
        {
            float angle = DirectionToAngle(direction);
            head.transform.SetPositionAndRotation(new Vector3(position.x, position.y, head.transform.position.z),
                Quaternion.Euler(0f, 0f, angle));
            StraightenBody(position, angle);
        }

        private void StraightenBody(Vector2 headPosition, float angle)
        {
            _angle = _targetAngle = angle;
            _positions[0] = headPosition;

            Vector2 back = -HeadDirection;
            for (int i = 1; i < _bodies.Count; i++)
            {
                _positions[i] = _positions[i - 1] + back * GetGap(_scales[i - 1], _scales[i]);

                Transform segment = _bodies[i].transform;
                Vector3 position = new(_positions[i].x, _positions[i].y, segment.position.z);
                segment.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, _angle));
            }
        }

        /// <summary>켜면 방의 벽을 뚫고 다닌다. 끄면 벽 속에 있던 마디는 방으로 나온 것부터 다시 벽에 막힌다.</summary>
        public void SetBurrowing(bool isBurrowing)
        {
            _isBurrowing = isBurrowing;
            if (!isBurrowing) return;

            for (int i = 0; i < _bodies.Count; i++)
            {
                _isBuried[i] = true;
                _renderers[i].sortingOrder = BuriedOrder;
            }
        }

        /// <summary>몸 전체가 방 밖으로 나가 보이지 않는지</summary>
        public bool IsAllHidden()
        {
            for (int i = 0; i < _bodies.Count; i++)
                if (!IsHidden(i)) return false;
            return true;
        }

        /// <summary>마디 하나가 벽 속에 완전히 들어갔는지</summary>
        public bool IsHidden(int index)
        {
            if (!_isBuried[index] || !HasArea) return false;

            float radius = _radiuses[index];
            Vector2 position = _positions[index];
            return position.x < moveArea.xMin - radius || position.x > moveArea.xMax + radius
                || position.y < moveArea.yMin - radius || position.y > moveArea.yMax + radius;
        }

        /// <summary>방 가장자리의 edge에서 inward로 나아가며 바위가 끝나는 곳을 찾는다. 모서리의 바위는 방 안쪽까지 나와 있다.</summary>
        public Vector2 FindSurface(Vector2 edge, Vector2 inward)
        {
            float limit = Mathf.Min(moveArea.width, moveArea.height) * 0.5f;
            for (float depth = 0f; depth < limit; depth += SurfaceStep)
            {
                Vector2 point = edge + inward * depth;
                if (!IsInRock(point + inward * 0.1f)) return point;
            }
            return edge;
        }

        private bool IsInRock(Vector2 point) => Physics2D.OverlapPoint(point, whatIsGround);

        private void UpdateBuried()
        {
            for (int i = 0; i < _bodies.Count; i++)
            {
                if (!_isBuried[i]) continue;

                // 벽 너머에 다른 굴이 있어도 비치지 않게 한다
                _renderers[i].enabled = !IsHidden(i);

                bool isInside = LimitToArea(_positions[i], _radiuses[i]) == _positions[i];
                if (_isBurrowing || !isInside || IsInRock(_positions[i])) continue;

                _isBuried[i] = false;
                _renderers[i].sortingOrder = _orders[i];
            }
        }

        private void AddBody(Rigidbody2D body, Vector2 position, float scale)
        {
            _bodies.Add(body);
            _positions.Add(position);
            _scales.Add(scale);
            _radiuses.Add(GetRadius(body));

            SpriteRenderer bodyRenderer = body.GetComponentInChildren<SpriteRenderer>();
            _renderers.Add(bodyRenderer);
            _orders.Add(bodyRenderer.sortingOrder);
            _isBuried.Add(false);
        }

        private static float GetRadius(Rigidbody2D body) =>
            body.GetComponent<CircleCollider2D>().radius * body.transform.lossyScale.x;

        /// <summary>마디 하나를 원래 크기의 growth배로 부풀린다. 마디 사이의 간격은 그대로다.</summary>
        public void SetGrowth(int index, float growth)
        {
            _bodies[index].transform.localScale = Vector3.one * (_scales[index] * growth);
            _radiuses[index] = GetRadius(_bodies[index]);
        }

        /// <summary>index번부터 꼬리까지 몸에서 뺀다. 뺀 마디는 없애지 않으므로 부른 쪽이 치운다.</summary>
        public void RemoveFrom(int index)
        {
            int count = _bodies.Count - index;
            _bodies.RemoveRange(index, count);
            _positions.RemoveRange(index, count);
            _scales.RemoveRange(index, count);
            _radiuses.RemoveRange(index, count);
            _renderers.RemoveRange(index, count);
            _orders.RemoveRange(index, count);
            _isBuried.RemoveRange(index, count);
        }

        /// <summary>이 방향으로 서서히 머리를 돌린다.</summary>
        public void SetDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f)
                _targetAngle = DirectionToAngle(direction);
        }

        /// <summary>켜면 스스로 움직이지 못하고 바닥으로 떨어져 늘어진다.</summary>
        public void SetLimp(bool isLimp)
        {
            _isLimp = isLimp;
            IsHeadLanded = false;
            _fallSpeeds = new float[_bodies.Count];
            _limpSide = GetLimpSide();
        }

        // 곧추서 있었다면 벽에 눌려 뭉치지 않게 방 가운데 쪽으로 눕는다
        private float GetLimpSide()
        {
            float tail = _positions[^1].x - _positions[0].x;
            if (Mathf.Abs(tail) >= LimpSideDistance) return Mathf.Sign(tail);
            if (RoomFloor.HasArea(moveArea)) return Mathf.Sign(moveArea.center.x - _positions[0].x);
            return -Mathf.Sign(HeadDirection.x);
        }

        private void FixedUpdate()
        {
            if (_isLimp)
            {
                FallHead();
                FallSegments();
                return;
            }

            MoveHead();
            FollowSegments();
            UpdateBuried();
        }

        private void MoveHead()
        {
            _angle = Mathf.MoveTowardsAngle(_angle, _targetAngle, turnSpeed * SpeedScale * TurnMultiplier * Time.fixedDeltaTime);
            _wiggleWeight = Mathf.MoveTowards(_wiggleWeight, WiggleMultiplier, 5f * Time.fixedDeltaTime);

            float moveAngle = _angle + Mathf.Sin(Time.time * wiggleSpeed) * wiggleAngle * _wiggleWeight;
            _positions[0] += AngleToDirection(moveAngle) * (Speed * Time.fixedDeltaTime);
            BounceHead();

            head.MovePosition(_positions[0]);
            head.MoveRotation(moveAngle);
        }

        private Vector2 ClampToArea(int index, Vector2 position) =>
            _isBuried[index] ? position : LimitToArea(position, _radiuses[index]);

        private Vector2 LimitToArea(Vector2 position, float radius)
        {
            if (!HasArea) return position;

            Vector2 margin = Vector2.one * radius;
            return Vector2.Max(moveArea.min + margin, Vector2.Min(moveArea.max - margin, position));
        }

        private void BounceHead()
        {
            Vector2 inside = ClampToArea(0, _positions[0]);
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
                _positions[i] = ClampToArea(i, position);

                _bodies[i].MovePosition(_positions[i]);
                _bodies[i].MoveRotation(DirectionToAngle(toFront));
            }
        }

        private void FallHead()
        {
            _positions[0] = Fall(0, _positions[0], out bool isLanded);
            IsHeadLanded |= isLanded;

            // 몸 반대쪽을 보며 납작하게 눕고, 정신을 못 차려 머리만 흔든다
            _targetAngle = _limpSide > 0f ? 180f : 0f;
            _angle = Mathf.MoveTowardsAngle(_angle, _targetAngle, LimpTurnSpeed * Time.fixedDeltaTime);

            head.MovePosition(_positions[0]);
            head.MoveRotation(_angle + Mathf.Sin(Time.time * wiggleSpeed) * wiggleAngle);
        }

        // 앞 마디와의 간격을 지키며 떨어진다
        private void FallSegments()
        {
            for (int i = 1; i < _bodies.Count; i++)
            {
                Vector2 front = _positions[i - 1];
                float gap = GetGap(_scales[i - 1], _scales[i]);
                float upright = Mathf.Abs((_positions[i] - front).normalized.y);

                Vector2 position = Fall(i, _positions[i], out _);
                position.x += _limpSide * upright * ToppleSpeed * Time.fixedDeltaTime;
                position = front + (position - front).normalized * gap;

                // 바닥에 막혀 앞 마디와 겹치면 옆으로 편다
                float floor = GetFloor(i, position);
                if (position.y < floor)
                {
                    float height = Mathf.Min(Mathf.Abs(floor - front.y), gap);
                    position = new Vector2(front.x + _limpSide * Mathf.Sqrt(gap * gap - height * height), floor);
                }

                _positions[i] = ClampToArea(i, position);

                _bodies[i].MovePosition(_positions[i]);
                _bodies[i].MoveRotation(DirectionToAngle(front - _positions[i]));
            }
        }

        private Vector2 Fall(int index, Vector2 position, out bool isLanded)
        {
            _fallSpeeds[index] = Mathf.Min(_fallSpeeds[index] + limpGravity * Time.fixedDeltaTime, MaxFallSpeed);
            position.y -= _fallSpeeds[index] * Time.fixedDeltaTime;

            float floor = GetFloor(index, position);
            isLanded = position.y <= floor;
            if (!isLanded) return position;

            _fallSpeeds[index] = 0f;
            position.y = floor;
            return position;
        }

        private float GetFloor(int index, Vector2 position) =>
            RoomFloor.GetHeight(moveArea, position, whatIsGround) + _radiuses[index];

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
