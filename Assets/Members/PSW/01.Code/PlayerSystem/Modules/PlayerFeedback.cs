using System;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>
    /// 때리고 맞는 순간의 연출. 평타는 체액만 튀고, 갈고리 기습과 피격은 게임이 잠깐 멈추며 화면이 흔들린다.
    /// </summary>
    public class PlayerFeedback : MonoModule
    {
        [Serializable]
        private struct Impact
        {
            [Tooltip("게임이 멈추는 시간(초)")]
            public float stopTime;
            public float shakePower;
            public float shakeTime;
        }

        [Tooltip("갈고리로 뒤로 이동한 뒤 멈춰 있는 동안 벤 것")]
        [SerializeField] private Impact ambush = new() { stopTime = 0.08f, shakePower = 0.3f, shakeTime = 0.22f };
        [Tooltip("플레이어가 맞은 것")]
        [SerializeField] private Impact hurt = new() { stopTime = 0.14f, shakePower = 0.45f, shakeTime = 0.35f };

        [Header("Splash")]
        [Tooltip("오른쪽(+X)으로 튀는 파티클")]
        [SerializeField] private ParticleSystem splash;
        [SerializeField] private int splashCount = 10;
        [SerializeField] private int ambushSplashCount = 26;

        private CameraShake _shake;
        private HealthModule _health;
        private bool _isStopped;
        private float _stopEnd;
        private float _lastTimeScale;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _shake = owner.GetModule<CameraShake>();
            _health = owner.GetComponent<HealthModule>();
            _health.OnDamage += HandleDamage;
        }

        private void OnDestroy()
        {
            if (_health != null)
                _health.OnDamage -= HandleDamage;
        }

        /// <summary>맞힌 자리마다 벤 방향으로 체액을 튀긴다.</summary>
        public void PlaySplash(Vector2 point, Vector2 direction, bool isAmbush)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            float halfArc = splash.shape.arc * 0.5f;
            splash.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, 0f, angle - halfArc));
            splash.Emit(isAmbush ? ambushSplashCount : splashCount);
        }

        public void PlayAmbush(Vector2 direction) => Play(ambush, direction);

        private void HandleDamage() => Play(hurt, Vector2.down);

        private void Play(Impact impact, Vector2 direction)
        {
            _shake.Shake(direction, impact.shakePower, impact.shakeTime);
            Stop(impact.stopTime);
        }

        private void Stop(float duration)
        {
            if (duration <= 0f) return;

            _stopEnd = Mathf.Max(_stopEnd, Time.unscaledTime + duration);
            if (_isStopped) return;

            _isStopped = true;
            _lastTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        private void Update()
        {
            if (_isStopped && Time.unscaledTime >= _stopEnd)
                Resume();
        }

        // 멈춘 채로 플레이어가 사라져도 게임이 계속 멈춰 있지 않게 한다
        private void OnDisable()
        {
            if (_isStopped) Resume();
        }

        private void Resume()
        {
            _isStopped = false;
            Time.timeScale = _lastTimeScale;
        }
    }
}
