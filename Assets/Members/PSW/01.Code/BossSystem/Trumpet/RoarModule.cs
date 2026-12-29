using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    /// <summary>입에서 부채꼴 충격파를 쏜다. 파도가 지나가는 순간 한 번 맞고 밀려난다.</summary>
    public class RoarModule : MonoModule
    {
        [Tooltip("오른쪽(+X)이 충격파가 나가는 방향")]
        [SerializeField] private Transform mouth;
        [SerializeField] private ParticleSystem wave;
        [SerializeField] private LayerMask whatIsTarget;
        [SerializeField] private float length = 9f;
        [SerializeField, Range(1f, 180f)] private float angle = 70f;
        [SerializeField] private float waveSpeed = 18f;
        [SerializeField] private float knockbackSpeed = 20f;
        [SerializeField] private float knockbackUpSpeed = 8f;

        private readonly List<HealthModule> _targets = new();
        private readonly HashSet<HealthModule> _hitTargets = new();

        private Vector2 _origin;
        private Vector2 _forward;
        private float _front;
        private int _damage;
        private bool _isPlaying;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            // 파도가 끝에 닿았을 때 그림의 폭이 부채꼴 폭과 같아지게 한다
            ParticleSystem.MainModule main = wave.main;
            main.startLifetime = length / waveSpeed;
            main.startSize = 2f * length * Mathf.Sin(angle * 0.5f * Mathf.Deg2Rad);

            ParticleSystem.VelocityOverLifetimeModule velocity = wave.velocityOverLifetime;
            velocity.x = waveSpeed;
        }

        public void Play(int damage)
        {
            _damage = damage;
            _origin = mouth.position;
            _forward = mouth.right;
            _front = 0f;
            _hitTargets.Clear();
            _isPlaying = true;
            wave.Play();
        }

        public void Stop()
        {
            _isPlaying = false;
            wave.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void FixedUpdate()
        {
            if (!_isPlaying) return;

            _front = Mathf.Min(_front + waveSpeed * Time.fixedDeltaTime, length);
            ConeArea.FindTargets(_origin, _forward, _front, angle, whatIsTarget, _targets);

            foreach (HealthModule target in _targets)
            {
                if (!_hitTargets.Add(target)) continue;

                BossSfx.Hit(target, _damage, BossSound.StRoarHit);
                Vector2 direction = ((Vector2)target.transform.position - _origin).normalized;
                ConeArea.Knockback(target, direction * knockbackSpeed + Vector2.up * knockbackUpSpeed);
            }

            if (_front >= length)
                _isPlaying = false;
        }

        private void OnDrawGizmosSelected()
        {
            if (mouth == null) return;

            Gizmos.color = Color.yellow;
            ConeArea.DrawGizmo(mouth, length, angle);
        }
    }
}
