using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Members.PSW._01.Code.LightingSystem
{
    /// <summary>조명이 숨 쉬듯 천천히 밝아졌다 어두워진다. 자리마다 박자가 다르다.</summary>
    [RequireComponent(typeof(Light2D))]
    public class LightPulse : MonoBehaviour
    {
        /// <summary>켜져 있는 모든 조명. LightPulseRunner가 화면에 보이는 것만 골라 움직인다.</summary>
        internal static readonly List<LightPulse> Active = new();

        [Tooltip("원래 밝기에서 오르내리는 비율")]
        [SerializeField, Range(0f, 1f)] private float amount = 0.18f;
        [SerializeField] private float speed = 1.3f;

        private Light2D _light;
        private float _intensity;
        private float _phase;

        /// <summary>중심에서 빛이 닿는 가장 먼 거리</summary>
        internal float Reach { get; private set; }

        private void Awake()
        {
            _light = GetComponent<Light2D>();
            _intensity = _light.intensity;
            _phase = transform.position.x + transform.position.y * 0.7f;
        }

        private void OnEnable()
        {
            Active.Add(this);
            LightPulseRunner.Ensure();
        }

        private void OnDisable() => Active.Remove(this);

        // 물은 조명을 만든 다음에 모양을 정하므로 Awake가 아니라 여기서 잰다
        private void Start()
        {
            if (_light.lightType != Light2D.LightType.Freeform)
            {
                Reach = _light.pointLightOuterRadius;
                return;
            }

            foreach (Vector3 point in _light.shapePath)
                Reach = Mathf.Max(Reach, ((Vector2)point).magnitude);
            Reach += _light.shapeLightFalloffSize;
        }

        internal void Pulse(float time) =>
            _light.intensity = _intensity * (1f + Mathf.Sin(time * speed + _phase) * amount);
    }
}
