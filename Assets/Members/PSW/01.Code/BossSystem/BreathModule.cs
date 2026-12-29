using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>입에서 부채꼴로 불을 뿜는다. 파티클 모양은 아래 판정 값에 자동으로 맞춘다.</summary>
    public class BreathModule : MonoModule
    {
        [Tooltip("오른쪽(+X)이 불이 나가는 방향")]
        [SerializeField] private ParticleSystem flame;
        [SerializeField] private LayerMask whatIsTarget;
        [SerializeField] private float length = 7f;
        [SerializeField, Range(1f, 180f)] private float angle = 40f;
        [Tooltip("불이 뻗어 나가는 속도")]
        [SerializeField] private float flameSpeed = 14f;

        private float _startTime;
        private bool _isPlaying;

        // 불이 실제로 닿은 곳까지만 판정한다
        private float CurrentLength => Mathf.Min(length, (Time.time - _startTime) * flameSpeed);

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            // 불꽃은 수명 끝에서 투명해지므로, 보이는 길이가 판정과 맞도록 조금 더 오래 살린다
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
            _startTime = Time.time;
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
            Vector2 origin = flame.transform.position;
            Vector2 forward = flame.transform.right;
            bool isHit = false;

            using var _ = OverlapQuery.Circle(origin, CurrentLength, whatIsTarget, out List<Collider2D> hits);
            foreach (Collider2D hit in hits)
            {
                if (!hit.TryGetComponent(out HealthModule health) || health.IsDead)
                    continue;

                Vector2 toTarget = (Vector2)hit.bounds.center - origin;
                if (Vector2.Angle(forward, toTarget) > angle * 0.5f)
                    continue;

                health.CastDamage(damage);
                isHit = true;
            }

            return isHit;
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
