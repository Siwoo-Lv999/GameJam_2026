using System;
using System.Collections;
using _LumenLib.PoolingSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    /// <summary>히드라에게 재생력을 주는 발광 버섯. 자라난 뒤 베어서 없앨 수 있다.</summary>
    [RequireComponent(typeof(HealthModule), typeof(Collider2D))]
    public class GlowMushroom : PoolingObject
    {
        private const float ShakeTime = 0.2f;

        [Tooltip("그림과 빛을 담은 자식. 밑동이 기준점")]
        [SerializeField] private Transform visual;
        [SerializeField] private float growTime = 0.6f;
        [SerializeField] private float witherTime = 0.35f;

        public event Action<GlowMushroom> OnBroken;

        private HealthModule _health;
        private Collider2D _collider;
        private float _shakeEndTime;

        private void Awake()
        {
            _collider = GetComponent<Collider2D>();
            _health = GetComponent<HealthModule>();
            _health.OnDamage += HandleDamage;
            _health.OnDead += Break;
        }

        public override void Init()
        {
            _health.Revive();
            _collider.enabled = true;
            _shakeEndTime = 0f;
            StartCoroutine(Scale(0f, 1f, growTime));
        }

        private void OnDestroy()
        {
            _health.OnDamage -= HandleDamage;
            _health.OnDead -= Break;
        }

        private void HandleDamage() => _shakeEndTime = Time.time + ShakeTime;

        private void Update()
        {
            float shake = Mathf.Max(_shakeEndTime - Time.time, 0f) / ShakeTime;
            visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 70f) * 12f * shake);
        }

        private void Break()
        {
            OnBroken?.Invoke(this);
            Wither();
        }

        /// <summary>시들어 사라진다.</summary>
        public void Wither()
        {
            _collider.enabled = false;
            StopAllCoroutines();
            StartCoroutine(WitherRoutine());
        }

        private IEnumerator WitherRoutine()
        {
            yield return Scale(visual.localScale.x, 0f, witherTime);
            ReturnToPool();
        }

        private IEnumerator Scale(float from, float to, float duration)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                visual.localScale = Vector3.one * Mathf.SmoothStep(from, to, time / duration);
                yield return null;
            }

            visual.localScale = Vector3.one * to;
        }
    }
}
