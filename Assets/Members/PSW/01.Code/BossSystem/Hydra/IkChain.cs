using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    /// <summary>
    /// FABRIK 방식의 IK. 끝점을 목표에 맞추고 뿌리를 제자리로 돌리는 것을 반복해 마디 위치를 구한다.
    /// 지난 프레임의 모양에서 이어서 풀기 때문에 움직임이 튀지 않는다.
    /// </summary>
    public class IkChain
    {
        private const int Iterations = 8;
        private const float Tolerance = 0.01f;

        public Vector2[] Points { get; }
        public Vector2 Tip => Points[^1];
        public Vector2 TipDirection => (Points[^1] - Points[^2]).normalized;

        private readonly float _maxBend;

        /// <param name="count">마디를 잇는 점의 수</param>
        /// <param name="maxBend">이웃한 마디끼리 꺾일 수 있는 최대 각도</param>
        public IkChain(int count, float maxBend)
        {
            Points = new Vector2[count];
            _maxBend = maxBend;
        }

        public void Reset(Vector2 root, Vector2 tip)
        {
            for (int i = 0; i < Points.Length; i++)
                Points[i] = Vector2.Lerp(root, tip, i / (Points.Length - 1f));
        }

        /// <summary>가운데를 물결 모양으로 민다. 다음 Solve가 이 모양을 살려서 풀어 흐느적거리게 보인다.</summary>
        public void Wave(float amount, float phase)
        {
            Vector2 side = Vector2.Perpendicular((Points[^1] - Points[0]).normalized);

            for (int i = 1; i < Points.Length - 1; i++)
            {
                float t = i / (Points.Length - 1f);
                Points[i] += side * (Mathf.Sin(phase - t * Mathf.PI * 2f) * Mathf.Sin(t * Mathf.PI) * amount);
            }
        }

        public void Solve(Vector2 root, Vector2 target, float length)
        {
            // 닿지 않는 거리면 목표 쪽으로 곧게 편다
            if (Vector2.Distance(root, target) >= length)
            {
                Reset(root, root + (target - root).normalized * length);
                return;
            }

            float segment = length / (Points.Length - 1);

            for (int n = 0; n < Iterations; n++)
            {
                Points[^1] = target;
                for (int i = Points.Length - 2; i >= 0; i--)
                    Points[i] = Points[i + 1] + GetDirection(Points[i + 1], Points[i]) * segment;

                Points[0] = root;
                Vector2 previous = Vector2.zero;
                for (int i = 1; i < Points.Length; i++)
                {
                    Vector2 direction = GetDirection(Points[i - 1], Points[i]);
                    if (i > 1)
                        direction = LimitBend(previous, direction);

                    Points[i] = Points[i - 1] + direction * segment;
                    previous = direction;
                }

                if (Vector2.Distance(Points[^1], target) < Tolerance) break;
            }
        }

        private Vector2 LimitBend(Vector2 previous, Vector2 direction)
        {
            float angle = Vector2.SignedAngle(previous, direction);
            if (Mathf.Abs(angle) <= _maxBend) return direction;

            return Quaternion.Euler(0f, 0f, Mathf.Clamp(angle, -_maxBend, _maxBend)) * previous;
        }

        private static Vector2 GetDirection(Vector2 from, Vector2 to)
        {
            Vector2 direction = to - from;
            return direction.sqrMagnitude > 0.000001f ? direction.normalized : Vector2.up;
        }
    }
}
