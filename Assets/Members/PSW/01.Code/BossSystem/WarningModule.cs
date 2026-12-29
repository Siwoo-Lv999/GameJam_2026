using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>공격 직전에 스프라이트를 깜빡여 예고한다.</summary>
    public class WarningModule : MonoModule
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Color warningColor = Color.white;
        [SerializeField] private float blinkInterval = 0.08f;

        private Color _originColor;
        private Color _blinkColor;
        private float _startTime;
        private bool _isPlaying;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _originColor = targetRenderer.color;
        }

        /// <summary>깜빡이지 않을 때의 색을 바꾼다. 투명한 정도는 그대로 둔다.</summary>
        public void SetOriginColor(Color color)
        {
            _originColor = color;
            color.a = targetRenderer.color.a;
            targetRenderer.color = color;
        }

        public void Play() => Play(warningColor);

        public void Play(Color color)
        {
            _blinkColor = color;
            _startTime = Time.time;
            _isPlaying = true;
        }

        public void Stop()
        {
            _isPlaying = false;
            targetRenderer.color = _originColor;
        }

        private void Update()
        {
            if (!_isPlaying) return;

            bool isOn = (int)((Time.time - _startTime) / blinkInterval) % 2 == 0;
            targetRenderer.color = isOn ? _blinkColor : _originColor;
        }
    }
}
