using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>카메라 높이에 따라 지상 배경과 동굴 배경을 서서히 바꾼다. 지상 배경은 동굴 배경보다 앞에 그려야 한다.</summary>
    [DefaultExecutionOrder(1000)]
    public class SurfaceBackdropFader : MonoBehaviour
    {
        [Tooltip("카메라가 이 높이보다 위면 지상 배경만 보인다")]
        [SerializeField] private float surfaceY = 29f;
        [Tooltip("카메라가 이 높이보다 아래면 동굴 배경만 보인다")]
        [SerializeField] private float caveY = 20f;
        [SerializeField] private SpriteRenderer[] surfaceRenderers;
        [Tooltip("지상에서는 숨길 것. 화면 위쪽 바위 띠처럼 하늘을 가리는 그림")]
        [SerializeField] private SpriteRenderer[] caveOnlyRenderers;

        private Transform _camera;

        private void LateUpdate()
        {
            if (_camera == null)
            {
                if (Camera.main == null) return;
                _camera = Camera.main.transform;
            }

            float surface = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(caveY, surfaceY, _camera.position.y));
            SetAlpha(surfaceRenderers, surface);
            SetAlpha(caveOnlyRenderers, 1f - surface);
        }

        private static void SetAlpha(SpriteRenderer[] renderers, float alpha)
        {
            foreach (SpriteRenderer target in renderers)
            {
                Color color = target.color;
                color.a = alpha;
                target.color = color;
                target.enabled = alpha > 0f;
            }
        }
    }
}
