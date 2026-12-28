using System.Collections.Generic;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 맵의 덩굴을 모아 두고 플레이어가 스치면 흔든다. 콜라이더가 없어 이동과 갈고리에 영향을 주지 않는다.
    /// </summary>
    public class MapVines : MonoBehaviour
    {
        // 플레이어 중심에서 이 거리 안의 덩굴이 밀린다
        private const float TouchRadius = 1.4f;
        private const float PushRate = 22f;
        private const float PushScale = 0.06f;
        private const float MaxPushSpeed = 0.6f;
        // 이보다 빠르면 달리거나 대시한 것이 아니라 순간이동이다
        private const float TeleportSpeed = 80f;

        private const float Stiffness = 26f;
        private const float Tension = 45f;
        private const float Damping = 3f;
        private const float RestThreshold = 0.00001f;

        [SerializeField] private Transform player;
        [SerializeField] private List<LineRenderer> lines = new();

        private Vine[] _vines;
        private Vector2 _lastPlayer;

        public int Count => lines.Count;

        public void Setup(Transform target) => player = target;

        public void Add(LineRenderer line) => lines.Add(line);

        private void Start()
        {
            _vines = new Vine[lines.Count];
            for (int i = 0; i < _vines.Length; i++)
                _vines[i] = new Vine(lines[i]);
            _lastPlayer = player.position;
        }

        private void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;
            Vector2 position = player.position;
            Vector2 velocity = (position - _lastPlayer) / deltaTime;
            _lastPlayer = position;

            if (velocity.sqrMagnitude > TeleportSpeed * TeleportSpeed) velocity = Vector2.zero;
            Vector2 push = Vector2.ClampMagnitude(velocity * PushScale, MaxPushSpeed);

            foreach (Vine vine in _vines)
            {
                if (push.sqrMagnitude > 0.01f) vine.Push(position, push, deltaTime);
                vine.Step(deltaTime);
            }
        }

        /// <summary>양 끝이 묶인 줄. 점마다 원래 자리로 돌아가려는 힘과 옆 점을 따라가는 힘을 받는다.</summary>
        private class Vine
        {
            private readonly LineRenderer _line;
            private readonly Vector3[] _rest;
            private readonly Vector3[] _points;
            private readonly Vector2[] _offsets;
            private readonly Vector2[] _velocities;
            private readonly Rect _touchArea;
            private bool _isMoving;

            public Vine(LineRenderer line)
            {
                _line = line;
                _rest = new Vector3[line.positionCount];
                line.GetPositions(_rest);
                _points = (Vector3[])_rest.Clone();
                _offsets = new Vector2[_rest.Length];
                _velocities = new Vector2[_rest.Length];

                Vector2 min = _rest[0], max = _rest[0];
                foreach (Vector3 point in _rest)
                {
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }

                // 흔들려서 벗어난 만큼까지 넉넉하게 잡는다
                Vector2 margin = Vector2.one * (TouchRadius + 1f);
                _touchArea = Rect.MinMaxRect(min.x - margin.x, min.y - margin.y, max.x + margin.x, max.y + margin.y);
            }

            public void Push(Vector2 center, Vector2 push, float deltaTime)
            {
                if (!_touchArea.Contains(center)) return;

                for (int i = 1; i < _rest.Length - 1; i++)
                {
                    float distance = Vector2.Distance(center, _points[i]);
                    if (distance >= TouchRadius) continue;

                    float strength = (1f - distance / TouchRadius) * PushRate * deltaTime;
                    _velocities[i] = Vector2.Lerp(_velocities[i], push, strength);
                    _isMoving = true;
                }
            }

            public void Step(float deltaTime)
            {
                if (!_isMoving) return;

                for (int i = 1; i < _offsets.Length - 1; i++)
                {
                    Vector2 bend = _offsets[i - 1] + _offsets[i + 1] - 2f * _offsets[i];
                    Vector2 force = bend * Tension - _offsets[i] * Stiffness - _velocities[i] * Damping;
                    _velocities[i] += force * deltaTime;
                }

                float energy = 0f;
                for (int i = 1; i < _offsets.Length - 1; i++)
                {
                    _offsets[i] += _velocities[i] * deltaTime;
                    energy = Mathf.Max(energy, _offsets[i].sqrMagnitude + _velocities[i].sqrMagnitude * 0.03f);
                }

                if (energy < RestThreshold)
                {
                    System.Array.Clear(_offsets, 0, _offsets.Length);
                    System.Array.Clear(_velocities, 0, _velocities.Length);
                    _isMoving = false;
                }

                for (int i = 0; i < _points.Length; i++)
                    _points[i] = _rest[i] + (Vector3)_offsets[i];
                _line.SetPositions(_points);
            }
        }
    }
}
