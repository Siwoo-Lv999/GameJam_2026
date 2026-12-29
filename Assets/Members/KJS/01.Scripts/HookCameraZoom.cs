using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.PlayerSystem.Modules;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    /// <summary>
    /// 갈고리로 적에게 끌려가 멈춰 있는 동안 화면을 살짝 넓힌다.
    /// 시네머신이 카메라 크기를 쓴 뒤에 실행해서, 원래 크기에 배율만 곱한다.
    /// </summary>
    [DefaultExecutionOrder(2000)]
    public class HookCameraZoom : MonoModule
    {
        [Tooltip("화면이 넓어지는 정도. 0.1이면 10%. 너무 크면 배경 그림의 끝이 보인다")]
        [SerializeField, Range(0f, 0.12f)] private float zoomOut = 0.1f;
        [Tooltip("넓어질 때 걸리는 시간. 짧을수록 확 넓어진다")]
        [SerializeField] private float zoomOutTime = 0.08f;
        [Tooltip("원래대로 돌아올 때 걸리는 시간")]
        [SerializeField] private float returnTime = 0.22f;
        [Tooltip("갈고리가 끝난 뒤 이만큼 기다렸다가 돌아온다. 적을 연달아 걸 때 화면이 출렁이지 않게 한다")]
        [SerializeField] private float returnDelay = 0.15f;

        private GrappleHookModule _hook;
        private Camera _camera;

        private float _zoom;
        private float _zoomVelocity;
        private float _wideEnd;
        private float _baseSize;
        private float _writtenSize;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _hook = owner.GetModule<GrappleHookModule>();
        }

        private void LateUpdate()
        {
            if (!FindCamera()) return;

            if (_hook.IsPiercing || _hook.IsHovering)
                _wideEnd = Time.time + returnDelay;

            // 시간이 멈춘 프레임에 SmoothDamp를 부르면 값이 깨진다
            if (Time.deltaTime > 0f)
            {
                bool isWide = Time.time < _wideEnd;
                _zoom = Mathf.SmoothDamp(_zoom, isWide ? zoomOut : 0f, ref _zoomVelocity, isWide ? zoomOutTime : returnTime);
            }

            // 내가 쓴 값과 다르면 시네머신 등 다른 곳에서 크기를 새로 정한 것이다
            if (_camera.orthographicSize != _writtenSize)
                _baseSize = _camera.orthographicSize;

            _camera.orthographicSize = _baseSize * (1f + _zoom);
            _writtenSize = _camera.orthographicSize;
        }

        private void OnDisable()
        {
            if (_camera != null && _camera.orthographicSize == _writtenSize)
                _camera.orthographicSize = _baseSize;

            _zoom = 0f;
            _zoomVelocity = 0f;
            _wideEnd = 0f;
        }

        private bool FindCamera()
        {
            if (_camera != null) return true;

            _camera = Camera.main;
            if (_camera == null) return false;

            _baseSize = _camera.orthographicSize;
            _writtenSize = _baseSize;
            return true;
        }
    }
}
