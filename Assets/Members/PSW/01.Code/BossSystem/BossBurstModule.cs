using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>보스가 죽으면 몸 곳곳이 조금씩 터지다가, 마지막에 온몸이 한꺼번에 터진다.</summary>
    public class BossBurstModule : MonoModule
    {
        [SerializeField] private BossBurst burstPrefab;
        [Tooltip("튀는 살점의 색. 하나씩 랜덤으로 고른다")]
        [SerializeField] private Color[] colors = { Color.white };

        [Header("Pop")]
        [Tooltip("온몸이 터지기 전에 조금씩 터지는 간격")]
        [SerializeField] private float popInterval = 0.12f;
        [SerializeField] private int popCount = 5;
        [SerializeField] private Vector2 popSpeed = new(2f, 6f);

        [Header("Burst")]
        [Tooltip("온몸에서 살점이 튀는 자리 사이의 거리. 작을수록 많이 튄다")]
        [SerializeField, Min(0.3f)] private float spacing = 0.8f;
        [SerializeField] private int countPerPoint = 3;
        [SerializeField] private Vector2 burstSpeed = new(4f, 13f);

        // 살점이 모두 바깥쪽으로만 나가면 고리처럼 보이므로 방향을 이만큼 흩는다
        private const float SpreadAngle = 50f;
        private const float CountPerArea = 8f;

        private readonly List<Vector2> _bodyPoints = new();
        private readonly List<Vector2> _points = new();
        private readonly List<LineRenderer> _lines = new();
        private Collider2D[] _colliders;
        private BossBurst _burst;
        private float _nextPopTime;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _colliders = owner.GetComponentsInChildren<Collider2D>(true);

            owner.GetComponentsInChildren(true, _lines);
            foreach (IBodyMark mark in owner.GetComponentsInChildren<IBodyMark>(true))
                _lines.Remove(mark.Mark as LineRenderer);
        }

        private void OnDestroy()
        {
            if (_burst != null) _burst.Finish();
        }

        /// <summary>조금씩 터지기 시작한다. 죽는 상태가 콜라이더를 끄기 전에 부른다.</summary>
        public void StartPopping()
        {
            FindPoints();
            _burst = PoolManager.Spawn(burstPrefab, transform.position, Quaternion.identity);
            _nextPopTime = Time.time;
        }

        /// <summary>온몸을 터뜨린다. 부른 뒤에 보스를 없앤다.</summary>
        public void Burst()
        {
            // 늘어지거나 떨어지면서 몸이 움직였을 수 있다
            FindPoints();

            Vector2 center = Vector2.zero;
            foreach (Vector2 point in _points)
                center += point / _points.Count;

            foreach (Vector2 point in _points)
            {
                Vector2 outward = point - center;
                if (outward.sqrMagnitude < 0.01f) outward = Random.insideUnitCircle;

                for (int i = 0; i < countPerPoint; i++)
                {
                    Quaternion spread = Quaternion.Euler(0f, 0f, Random.Range(-SpreadAngle, SpreadAngle));
                    Emit(point, spread * outward.normalized, burstSpeed);
                }
            }
        }

        /// <summary>보스는 그대로 두고 한 곳만 터뜨린다. 딸린 몸이 터질 때 쓴다.</summary>
        public void BurstAt(Vector2 center, float radius)
        {
            BossBurst burst = PoolManager.Spawn(burstPrefab, center, Quaternion.identity);
            int count = Mathf.CeilToInt(radius * radius * CountPerArea);

            for (int i = 0; i < count; i++)
            {
                Vector2 offset = Random.insideUnitCircle;
                burst.Emit(center + offset * (radius * 0.5f), offset.normalized * Random.Range(burstSpeed.x, burstSpeed.y),
                    colors[Random.Range(0, colors.Length)]);
            }

            burst.Finish();
        }

        private void Update()
        {
            if (_burst == null || Time.time < _nextPopTime) return;

            _nextPopTime = Time.time + popInterval;
            Vector2 point = _points[Random.Range(0, _points.Count)];
            for (int i = 0; i < popCount; i++)
                Emit(point, Random.insideUnitCircle.normalized, popSpeed);
        }

        private void Emit(Vector2 point, Vector2 direction, Vector2 speed) =>
            _burst.Emit(point, direction * Random.Range(speed.x, speed.y), colors[Random.Range(0, colors.Length)]);

        private void FindPoints()
        {
            FindBodyPoints();

            _points.Clear();
            _points.AddRange(_bodyPoints);
            foreach (LineRenderer line in _lines)
                if (line != null && line.enabled && line.gameObject.activeInHierarchy) AddLinePoints(line);

            if (_points.Count == 0) _points.Add(transform.position);
        }

        // 보스마다 그리는 방식이 달라서 콜라이더 안을 고르게 훑는다. 콜라이더가 모두 꺼졌으면 전에 구한 자리를 쓴다
        private void FindBodyPoints()
        {
            bool isCleared = false;
            foreach (Collider2D body in _colliders)
            {
                if (body == null || !body.isActiveAndEnabled) continue;

                if (!isCleared) _bodyPoints.Clear();
                isCleared = true;

                Bounds bounds = body.bounds;
                for (float x = bounds.min.x + spacing * 0.5f; x < bounds.max.x; x += spacing)
                {
                    for (float y = bounds.min.y + spacing * 0.5f; y < bounds.max.y; y += spacing)
                    {
                        Vector2 point = new(x, y);
                        if (body.OverlapPoint(point)) _bodyPoints.Add(point);
                    }
                }
            }
        }

        // 촉수와 꼬리는 선으로 그려서 콜라이더가 없다
        private void AddLinePoints(LineRenderer line)
        {
            Vector2 last = Vector2.positiveInfinity;
            for (int i = 0; i < line.positionCount; i++)
            {
                Vector3 position = line.GetPosition(i);
                Vector2 point = line.useWorldSpace ? position : line.transform.TransformPoint(position);
                if (Vector2.Distance(point, last) < spacing) continue;

                last = point;
                _points.Add(point);
            }
        }
    }
}
