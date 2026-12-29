using System;
using _LumenLib.ModuleSystem;
using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>
    /// 때리고 맞는 순간의 연출. 맞히면 체액이 튀고 빛이 번쩍이며 화면이 살짝 흔들린다. 갈고리 기습과 피격은 게임이 잠깐 멈추고 더 크게 흔들린다.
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

        [Serializable]
        private struct Flash
        {
            public Color color;
            public float intensity;
            public float radius;
            [Tooltip("꺼질 때까지의 시간(초). 게임이 멈춰도 흐른다")]
            public float time;
        }

        [Tooltip("평타로 맞힌 것. 흔들림은 베기 세기만큼 커진다")]
        [SerializeField] private Impact hit = new() { stopTime = 0f, shakePower = 0.07f, shakeTime = 0.1f };
        [Tooltip("갈고리가 적에 꽂힌 것")]
        [SerializeField] private Impact latch = new() { stopTime = 0.06f, shakePower = 0.1f, shakeTime = 0.1f };
        [Tooltip("적을 뚫고 뒤에 도착한 것")]
        [SerializeField] private Impact arrive = new() { stopTime = 0f, shakePower = 0.28f, shakeTime = 0.2f };
        [Tooltip("갈고리로 뒤로 이동한 뒤 멈춰 있는 동안 벤 것")]
        [SerializeField] private Impact ambush = new() { stopTime = 0.08f, shakePower = 0.3f, shakeTime = 0.22f };
        [Tooltip("플레이어가 맞은 것")]
        [SerializeField] private Impact hurt = new() { stopTime = 0.14f, shakePower = 0.45f, shakeTime = 0.35f };

        [Header("Splash")]
        [Tooltip("오른쪽(+X)으로 튀는 파티클")]
        [SerializeField] private ParticleSystem splash;
        [SerializeField] private int splashCount = 10;
        [SerializeField] private int ambushSplashCount = 26;
        [Tooltip("크리티컬일 때 체액 위에 더하는 파티클")]
        [SerializeField] private ParticleSystem criticalSpark;
        [SerializeField] private int criticalSparkCount = 18;

        [Header("Flash")]
        [SerializeField] private Light2D flashLight;
        [SerializeField] private Flash hitFlash = new() { color = new Color(1f, 0.9f, 0.7f), intensity = 1.2f, radius = 3.5f, time = 0.12f };
        [SerializeField] private Flash ambushFlash = new() { color = new Color(1f, 0.75f, 0.45f), intensity = 2.4f, radius = 6.5f, time = 0.25f };
        [SerializeField] private Flash hurtFlash = new() { color = new Color(1f, 0.25f, 0.2f), intensity = 1.8f, radius = 7f, time = 0.35f };

        [Header("Sound")]
        [Tooltip("플레이어가 맞을 때 난다")]
        [SerializeField] private SoundClipSO hurtSound;

        private CameraShake _shake;
        private HealthModule _health;
        private bool _isStopped;
        private float _stopEnd;
        private float _lastTimeScale;
        private Flash _flash;
        private float _flashEnd;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _shake = owner.GetModule<CameraShake>();
            _health = owner.GetComponent<HealthModule>();
            _health.OnDamage += HandleDamage;
            flashLight.enabled = false;
        }

        private void OnDestroy()
        {
            if (_health != null)
                _health.OnDamage -= HandleDamage;
        }

        /// <summary>맞힌 자리에서 벤 방향으로 체액을 튀기고 빛을 번쩍인다.</summary>
        public void PlaySplash(Vector2 point, Vector2 direction, bool isAmbush)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            float halfArc = splash.shape.arc * 0.5f;
            splash.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, 0f, angle - halfArc));
            splash.Emit(isAmbush ? ambushSplashCount : splashCount);
            PlayFlash(isAmbush ? ambushFlash : hitFlash, point);
        }

        /// <summary>크리티컬로 맞힌 자리에서 사방으로 불꽃이 튄다. PlaySplash에 더해서 부른다.</summary>
        public void PlayCritical(Vector2 point)
        {
            criticalSpark.transform.position = point;
            criticalSpark.Emit(criticalSparkCount);
        }

        /// <summary>갈고리가 꽂힌 자리에서 쏜 쪽으로 체액이 튄다.</summary>
        public void PlayLatch(Vector2 point, Vector2 direction)
        {
            PlaySplash(point, -direction, false);
            Play(latch, direction);
        }

        public void PlayArrive(Vector2 direction) => Play(arrive, direction);

        /// <summary>평타로 맞힌 연출. power는 베기 세기 배율이다.</summary>
        public void PlayHit(Vector2 direction, float power)
        {
            Impact impact = hit;
            impact.shakePower *= power;
            Play(impact, direction);
        }

        // Called once per swing, even when it defeats several enemies.
        public void PlayKill(Vector2 direction, float power, bool isAmbush)
        {
            float speed = Mathf.Clamp01(power - 1f);
            Impact impact = isAmbush ? ambush : hit;
            impact.stopTime = Mathf.Max(impact.stopTime, .09f + .018f * speed);
            impact.shakePower = Mathf.Max(impact.shakePower, .19f + .09f * speed);
            impact.shakeTime = Mathf.Max(impact.shakeTime, .16f + .04f * speed);
            Play(impact, direction);
        }

        public void PlayAmbush(Vector2 direction) => Play(ambush, direction);

        private void HandleDamage()
        {
            Play(hurt, Vector2.down);
            PlayFlash(hurtFlash, _health.transform.position);
            if (ServiceLocator.TryGet(out SoundManager sound)) sound.Play(hurtSound);
        }

        private void PlayFlash(Flash flash, Vector2 point)
        {
            // 큰 빛이 남아 있으면 작은 빛으로 덮지 않는다
            if (flashLight.enabled && flashLight.intensity > flash.intensity) return;

            _flash = flash;
            _flashEnd = Time.unscaledTime + flash.time;
            flashLight.transform.position = point;
            flashLight.color = flash.color;
            flashLight.intensity = flash.intensity;
            flashLight.pointLightOuterRadius = flash.radius;
            flashLight.enabled = true;
        }

        private void FadeFlash()
        {
            float left = Mathf.Clamp01((_flashEnd - Time.unscaledTime) / _flash.time);
            flashLight.intensity = _flash.intensity * left;
            flashLight.enabled = left > 0f;
        }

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
            if (flashLight.enabled) FadeFlash();
        }

        // 멈춘 채로 플레이어가 사라져도 게임이 계속 멈춰 있지 않게 한다
        private void OnDisable()
        {
            if (_isStopped) Resume();
            if (flashLight != null) flashLight.enabled = false;
        }

        private void Resume()
        {
            _isStopped = false;
            Time.timeScale = _lastTimeScale;
        }
    }
}
