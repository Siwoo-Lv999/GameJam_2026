using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Members.PSW._01.Code.LightingSystem
{
    /// <summary>조명이 숨 쉬듯 천천히 밝아졌다 어두워진다. 자리마다 박자가 다르다.</summary>
    [RequireComponent(typeof(Light2D))]
    public class LightPulse : MonoBehaviour
    {
        [Tooltip("원래 밝기에서 오르내리는 비율")]
        [SerializeField, Range(0f, 1f)] private float amount = 0.18f;
        [SerializeField] private float speed = 1.3f;

        private Light2D _light;
        private float _intensity;
        private float _phase;

        private void Awake()
        {
            _light = GetComponent<Light2D>();
            _intensity = _light.intensity;
            _phase = transform.position.x + transform.position.y * 0.7f;
        }

        private void Update() =>
            _light.intensity = _intensity * (1f + Mathf.Sin(Time.time * speed + _phase) * amount);
    }
}
