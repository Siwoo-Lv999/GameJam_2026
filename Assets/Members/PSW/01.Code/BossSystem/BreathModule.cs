using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>입에서 부채꼴로 불을 뿜는다. 머리가 돌아도 보이는 대로만 맞도록 불꽃 하나하나로 판정한다.</summary>
    public class BreathModule : MonoModule
    {
        [Tooltip("오른쪽(+X)이 불이 나가는 방향")]
        [SerializeField] private ParticleSystem flame;
        [SerializeField] private LayerMask whatIsTarget;
        [SerializeField] private float length = 7f;
        [SerializeField, Range(1f, 180f)] private float angle = 40f;
        [Tooltip("불이 뻗어 나가는 속도")]
        [SerializeField] private float flameSpeed = 14f;
        [Tooltip("불꽃 그림 크기에서 실제로 맞는 비율. 1이면 그림 가장자리까지 맞는다")]
        [SerializeField, Range(0.1f, 1f)] private float hitScale = 0.7f;

        // 머리가 움직이며 뒤에 남긴 불꽃까지 살필 만큼 넓게 찾는다
        private const float SearchScale = 2f;
        // 이보다 작아진 불씨는 잘 안 보이므로 맞지 않는다
        private const float MinHitSize = 0.5f;

        private ParticleSystem.Particle[] _particles;
        private bool _isPlaying;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _particles = new ParticleSystem.Particle[flame.main.maxParticles];

            // 불꽃은 수명 끝에서 작아지므로, 보이는 길이가 length와 맞도록 조금 더 오래 살린다
            float lifetime = length / flameSpeed * 1.25f;
            ParticleSystem.MainModule main = flame.main;
            main.startSpeed = flameSpeed;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.85f, lifetime);

            ParticleSystem.ShapeModule shape = flame.shape;
            shape.arc = angle;
            shape.rotation = new Vector3(0f, 0f, -angle * 0.5f);
        }

        public void Play()
        {
            _isPlaying = true;
            flame.Play();
            BossSfx.Play(BossSound.TaFire);
        }

        /// <summary>새 불만 멈추고, 이미 나온 불은 자연스럽게 사라지게 둔다.</summary>
        public void Stop()
        {
            flame.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            StopSound();
        }

        private void OnDisable() => StopSound();

        private void StopSound()
        {
            if (_isPlaying) BossSfx.Stop(BossSound.TaFire, 0.25f);
            _isPlaying = false;
        }

        public bool TryAttack(int damage)
        {
            int count = flame.GetParticles(_particles);
            bool isHit = false;

            using var _ = OverlapQuery.Circle(flame.transform.position, length * SearchScale, whatIsTarget, out List<Collider2D> hits);
            foreach (Collider2D hit in hits)
            {
                if (!hit.TryGetComponent(out HealthModule health) || health.IsDead)
                    continue;

                if (!IsBurning(hit, count))
                    continue;

                health.CastDamage(damage);
                isHit = true;
            }

            return isHit;
        }

        private bool IsBurning(Collider2D target, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float size = _particles[i].GetCurrentSize(flame);
                if (size < MinHitSize) continue;

                Vector2 position = _particles[i].position;
                float radius = size * 0.5f * hitScale;
                if ((target.ClosestPoint(position) - position).sqrMagnitude <= radius * radius) return true;
            }

            return false;
        }

        private void OnDrawGizmosSelected()
        {
            if (flame == null) return;

            Transform mouth = flame.transform;
            Vector3 up = Quaternion.Euler(0f, 0f, angle * 0.5f) * mouth.right * length;
            Vector3 down = Quaternion.Euler(0f, 0f, -angle * 0.5f) * mouth.right * length;

            Gizmos.color = Color.green;
            Gizmos.DrawRay(mouth.position, up);
            Gizmos.DrawRay(mouth.position, down);
            Gizmos.DrawLine(mouth.position + up, mouth.position + down);
        }
    }
}
