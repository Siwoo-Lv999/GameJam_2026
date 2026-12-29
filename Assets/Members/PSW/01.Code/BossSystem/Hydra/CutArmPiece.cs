using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    /// <summary>잘려 나온 촉수 조각. 바닥에 쓰러진 뒤 흐려지며 사라진다.</summary>
    public class CutArmPiece : MonoBehaviour
    {
        private const int PointCount = 14;
        private const float Gravity = 32f;
        private const float LifeTime = 1.6f;
        private const float FadeTime = 0.5f;
        // 선 굵기의 절반쯤 띄워야 바닥에 묻히지 않는다
        private const float FloorGap = 0.2f;

        private readonly Vector3[] _points = new Vector3[PointCount];
        private readonly Vector2[] _velocities = new Vector2[PointCount];

        private LineRenderer _line;
        private Color _color;
        private float _floor;
        private float _age;

        /// <summary>source와 같은 그림으로 start에서 end까지 이어진 조각을 떨어뜨린다. side는 쓰러지는 쪽이고 0이면 그대로 떨어진다.</summary>
        public static CutArmPiece Drop(LineRenderer source, Vector2 start, Vector2 end, float side, float floor, Transform parent)
        {
            LineRenderer line = Instantiate(source, parent);
            line.name = "Hydra arm piece";
            CutArmPiece piece = line.gameObject.AddComponent<CutArmPiece>();
            piece.Begin(line, start, end, side, floor);
            return piece;
        }

        private void Begin(LineRenderer line, Vector2 start, Vector2 end, float side, float floor)
        {
            _line = line;
            _line.textureScale = Vector2.one;
            _line.positionCount = PointCount;
            _color = line.startColor;
            _floor = floor + FloorGap;

            for (int i = 0; i < PointCount; i++)
            {
                float progress = i / (PointCount - 1f);
                _points[i] = Vector2.Lerp(start, end, progress);
                // 높은 곳일수록 바닥에 늦게 닿으므로, 닿았을 때 길이만큼 옆으로 눕게 속도를 맞춘다
                float fall = Mathf.Sqrt(2f * Mathf.Max(_points[i].y - _floor, 0.01f) / Gravity);
                _velocities[i] = Vector2.right * (side * Mathf.Abs(_points[i].y - start.y) / Mathf.Max(fall, 0.05f));
            }

            _line.SetPositions(_points);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= LifeTime)
            {
                Destroy(gameObject);
                return;
            }

            for (int i = 0; i < PointCount; i++)
            {
                if (_points[i].y <= _floor) continue;

                _velocities[i].y -= Gravity * Time.deltaTime;
                _points[i] += (Vector3)(_velocities[i] * Time.deltaTime);
                _points[i].y = Mathf.Max(_points[i].y, _floor);
            }

            _line.SetPositions(_points);
            Color color = _color;
            color.a *= Mathf.Clamp01((LifeTime - _age) / FadeTime);
            _line.startColor = _line.endColor = color;
        }
    }
}
