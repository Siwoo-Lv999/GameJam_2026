using System;
using UnityEngine;

namespace Members.PSW._01.Code.EndingSystem
{
    /// <summary>
    /// 동굴 속 플레이어에서 카메라를 계속 축소해, 그 세계가 플라스크 속 흙을 현미경으로 본 것이었음을 보여 준다.
    /// 동굴 → 접안렌즈의 둥근 시야 → 플라스크와 현미경이 놓인 연구실 순서로 이어진다.
    /// 이 오브젝트의 위치가 현미경이 보고 있는 흙의 한 점이다.
    /// </summary>
    public class EndingZoom : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [Tooltip("다 축소했을 때 카메라가 놓일 자리")]
        [SerializeField] private Transform finalView;

        [Header("Size (카메라 크기)")]
        [Tooltip("플레이어를 가까이 비추는 크기")]
        [SerializeField, Min(0.001f)] private float startSize = 0.0105f;
        [Tooltip("접안렌즈의 둥근 시야가 다 보이는 크기")]
        [SerializeField, Min(0.001f)] private float lensSize = 0.142f;
        [Tooltip("연구실이 다 보이는 크기")]
        [SerializeField, Min(0.001f)] private float finalSize = 5.6f;

        [Header("Time")]
        [SerializeField, Min(0f)] private float startHold = 2f;
        [SerializeField, Min(0.01f)] private float lensTime = 7f;
        [SerializeField, Min(0f)] private float lensHold = 1.8f;
        [SerializeField, Min(0.01f)] private float labTime = 7f;

        [Header("Layer")]
        [Tooltip("둥근 시야 안에 보이는 동굴")]
        [SerializeField] private GameObject cave;
        [Tooltip("둥근 시야 바깥의 어둠")]
        [SerializeField] private SpriteRenderer darkness;
        [SerializeField] private SpriteRenderer lensEdge;
        [SerializeField] private SpriteRenderer reticle;
        [Tooltip("멀어진 동굴을 대신하는 밝은 점")]
        [SerializeField] private SpriteRenderer spot;
        [SerializeField, Range(0f, 1f)] private float reticleAlpha = 0.4f;
        [Tooltip("연구실이 보일 때 밝은 점의 진하기. 낮추면 밑의 흙이 비친다")]
        [SerializeField, Range(0f, 1f)] private float finalSpotAlpha = 0.3f;

        /// <summary>연구실이 다 보였을 때 한 번</summary>
        public event Action OnFinished;

        public float Duration => startHold + lensTime + lensHold + labTime;

        private float _time;
        private bool _isFinished;

        private void Start() => Show(0f);

        private void Update()
        {
            if (_isFinished) return;

            _time += Time.deltaTime;
            Show(_time);

            if (_time < Duration) return;
            _isFinished = true;
            OnFinished?.Invoke();
        }

        /// <summary>시작한 지 time초 뒤의 화면으로 맞춘다.</summary>
        public void Show(float time)
        {
            float toLens = Ease((time - startHold) / lensTime);
            float toLab = Ease((time - startHold - lensTime - lensHold) / labTime);
            float size = toLab > 0f ? Zoom(lensSize, finalSize, toLab) : Zoom(startSize, lensSize, toLens);
            targetCamera.orthographicSize = size;

            // 크기에 비례해 옮겨야 흙의 한 점에서 똑바로 물러나는 것처럼 보인다
            Vector3 center = transform.position;
            Vector3 view = Vector3.Lerp(center, finalView.position, Mathf.InverseLerp(lensSize, finalSize, size));
            targetCamera.transform.position = new Vector3(view.x, view.y, targetCamera.transform.position.z);

            float far = size / lensSize;
            float hidden = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.2f, 4.5f, far));
            SetAlpha(darkness, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.05f, 3f, far)));
            SetAlpha(lensEdge, 1f - hidden);
            SetAlpha(spot, hidden * Mathf.Lerp(1f, finalSpotAlpha, Mathf.InverseLerp(4.5f, 14f, far)));
            SetAlpha(reticle, reticleAlpha * Mathf.InverseLerp(0.5f, 0.95f, far) * (1f - Mathf.InverseLerp(1.05f, 2f, far)));
            cave.SetActive(hidden < 1f);
        }

        // 크기를 곱으로 바꿔야 멀어지는 속도가 일정해 보인다
        private static float Zoom(float from, float to, float progress) => from * Mathf.Pow(to / from, progress);

        private static float Ease(float progress) => Mathf.SmoothStep(0f, 1f, progress);

        private static void SetAlpha(SpriteRenderer target, float alpha)
        {
            Color color = target.color;
            color.a = alpha;
            target.color = color;
            target.enabled = alpha > 0f;
        }
    }
}
