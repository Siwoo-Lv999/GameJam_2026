using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>선의 물결을 끝 쪽으로 흘려보내 물줄기가 흐르는 것처럼 보이게 한다.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public class FlowingLine : MonoBehaviour
    {
        [SerializeField] private float width = 0.07f;
        [SerializeField] private float waveLength = 1.4f;
        [SerializeField] private float speed = 7f;

        private LineRenderer _line;
        private Vector3[] _points;
        private Vector3[] _moved;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _points = new Vector3[_line.positionCount];
            _moved = new Vector3[_points.Length];
            _line.GetPositions(_points);
        }

        private void Update()
        {
            if (!_line.isVisible) return;

            for (int i = 0; i < _points.Length; i++)
            {
                Vector3 point = _points[i];
                float phase = (point.y + Time.time * speed) * Mathf.PI * 2f / waveLength + _points[0].x * 5f;
                point.x += Mathf.Sin(phase) * width;
                _moved[i] = point;
            }
            _line.SetPositions(_moved);
        }
    }
}
