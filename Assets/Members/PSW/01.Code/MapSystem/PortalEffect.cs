using System;
using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>파티클로 그리는 양자 포탈. 풀에서 나오면 가운데에서부터 열리고, 닫으면 오므라든 뒤 풀로 돌아간다.</summary>
    public class PortalEffect : PoolingObject
    {
        [Serializable]
        private struct Layer
        {
            public ParticleSystem system;
            [Tooltip("포탈 색에 섞는 흰색")]
            [Range(0f, 1f)] public float whiteness;
            [Range(0f, 1f)] public float alpha;
        }

        [SerializeField] private Layer[] layers;
        [SerializeField] private Light2D glow;
        [Tooltip("열리는 정도. 끝에서 살짝 커졌다 돌아오게 한다")]
        [SerializeField] private AnimationCurve openCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private float openTime = 0.6f;
        [SerializeField] private float closeTime = 0.35f;

        private float _glowIntensity;
        private float _progress;
        private bool _isClosing;

        private void Awake() => _glowIntensity = glow.intensity;

        public override void Init()
        {
            _progress = 0f;
            _isClosing = false;
            Show();
        }

        public void Open(Color color)
        {
            glow.color = color;
            foreach (Layer layer in layers)
            {
                Color dark = color;
                Color bright = Color.Lerp(color, Color.white, layer.whiteness);
                dark.a = bright.a = layer.alpha;
                ParticleSystem.MainModule main = layer.system.main;
                main.startColor = new ParticleSystem.MinMaxGradient(dark, bright);
                layer.system.Play();
            }
        }

        public void Close()
        {
            _isClosing = true;
            foreach (Layer layer in layers)
                layer.system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        private void Update()
        {
            _progress = Mathf.MoveTowards(_progress, _isClosing ? 0f : 1f, Time.deltaTime / (_isClosing ? closeTime : openTime));
            Show();
            if (_isClosing && _progress <= 0f) ReturnToPool();
        }

        private void Show()
        {
            float size = openCurve.Evaluate(_progress);
            transform.localScale = new Vector3(size, size, 1f);
            glow.intensity = _glowIntensity * _progress * (0.9f + 0.1f * Mathf.Sin(Time.time * 5f));
        }

        public override void OnPush()
        {
            foreach (Layer layer in layers)
                layer.system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
