using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>
    /// 메인 카메라를 한 방향으로 짧게 튕긴다. 시네머신이 자리를 잡은 뒤, 배경이 카메라를 따라가기 전에 더해야 해서 실행 순서를 맞춘다.
    /// 히트스톱 중에도 흔들리도록 멈추지 않는 시간을 쓴다.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public class CameraShake : MonoModule
    {
        [Tooltip("1초에 흔들리는 횟수")]
        [SerializeField] private float frequency = 22f;

        private Transform _camera;
        private Vector3 _offset;
        private Vector2 _direction;
        private float _power;
        private float _duration;
        private float _startTime;

        /// <summary>direction으로 power만큼 밀렸다가 duration초 동안 흔들리며 돌아온다.</summary>
        public void Shake(Vector2 direction, float power, float duration)
        {
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
            _power = power;
            _duration = duration;
            _startTime = Time.unscaledTime;
        }

        // 카메라를 직접 옮기는 씬에서도 흔들린 만큼 밀려나지 않게 되돌린다
        private void Update() => RemoveOffset();

        private void OnDisable() => RemoveOffset();

        private void LateUpdate()
        {
            float time = Time.unscaledTime - _startTime;
            if (_duration <= 0f || time >= _duration) return;

            if (_camera == null)
            {
                if (Camera.main == null) return;
                _camera = Camera.main.transform;
            }

            float remain = 1f - time / _duration;
            float swing = Mathf.Cos(time * frequency * Mathf.PI * 2f) * remain * remain;
            Vector3 position = _camera.position;
            _camera.position = position + (Vector3)(_direction * (_power * swing));
            _offset = _camera.position - position;
        }

        private void RemoveOffset()
        {
            if (_camera != null) _camera.position -= _offset;
            _offset = Vector3.zero;
        }
    }
}
