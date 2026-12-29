using System.Collections.Generic;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    /// <summary>광합성하는 이끼. 주기적으로 기포를 뿜어 닿은 플레이어와 몬스터를 다치게 하고 위로 밀어 올린다.</summary>
    public class MossVent : MonoBehaviour
    {
        private enum Phase { Rest, Warning, Erupt }

        [Tooltip("이끼 그림. 밑동이 기준점")]
        [SerializeField] private Transform visual;
        [SerializeField] private ParticleSystem bubbles;

        [Header("Time")]
        [SerializeField] private float restTime = 5f;
        [Tooltip("뿜기 전에 부르르 떠는 시간")]
        [SerializeField] private float warningTime = 1.1f;
        [SerializeField] private float eruptTime = 1.3f;

        [Header("Hit")]
        [Tooltip("기포 기둥의 너비와 높이")]
        [SerializeField] private Vector2 columnSize = new(2.2f, 6f);
        [Tooltip("플레이어와 몬스터")]
        [SerializeField] private LayerMask whatIsTarget;
        [SerializeField] private LayerMask whatIsPlayer;
        [SerializeField] private int playerDamage = 1;
        [SerializeField] private int enemyDamage = 10;
        [SerializeField] private float liftSpeed = 20f;
        [Tooltip("물곰처럼 무거운 보스가 들썩이는 속도")]
        [SerializeField] private float bossLiftSpeed = 9f;

        [Header("Bubble")]
        [SerializeField] private float warningRate = 6f;
        [SerializeField] private float eruptRate = 55f;

        private const float WitherTime = 0.5f;

        private readonly HashSet<HealthModule> _hits = new();
        private Phase _phase;
        private float _phaseEndTime;

        private void Awake() => SetPhase(Phase.Rest, restTime, 0f);

        /// <summary>여러 개가 한꺼번에 뿜지 않도록 첫 기포를 늦춘다.</summary>
        public void Delay(float time) => _phaseEndTime += time;

        private void Update()
        {
            float shake = _phase == Phase.Warning ? 0.07f : _phase == Phase.Erupt ? 0.14f : 0f;
            float wave = Mathf.Sin(Time.time * 38f) * shake;
            visual.localScale = new Vector3(1f - wave, 1f + wave, 1f);

            if (_phase == Phase.Erupt) HitColumn();
            if (Time.time < _phaseEndTime) return;

            switch (_phase)
            {
                case Phase.Rest:
                    SetPhase(Phase.Warning, warningTime, warningRate);
                    break;
                case Phase.Warning:
                    _hits.Clear();
                    SetPhase(Phase.Erupt, eruptTime, eruptRate);
                    break;
                case Phase.Erupt:
                    SetPhase(Phase.Rest, restTime, 0f);
                    break;
            }
        }

        // 한 번 뿜을 때 대상마다 한 번만 맞는다
        private void HitColumn()
        {
            Vector2 center = (Vector2)transform.position + Vector2.up * (columnSize.y * 0.5f);

            using var _ = OverlapQuery.Box(center, columnSize, 0f, whatIsTarget, out List<Collider2D> hits);
            foreach (Collider2D hit in hits)
            {
                if (!hit.TryGetComponent(out HealthModule health) || health.IsDead || !_hits.Add(health)) continue;

                if (health is TardigradeHealthModule tardigrade)
                {
                    LiftBoss(tardigrade);
                    continue;
                }

                bool isPlayer = (whatIsPlayer & (1 << hit.gameObject.layer)) != 0;
                health.CastDamage(isPlayer ? playerDamage : enemyDamage);

                if (!health.IsDead && hit.attachedRigidbody != null && hit.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic)
                    ConeArea.Knockback(health, new Vector2(hit.attachedRigidbody.linearVelocityX, liftSpeed));
            }
        }

        private void LiftBoss(TardigradeHealthModule tardigrade)
        {
            // 도약 중에는 떨어질 자리가 틀어지지 않게 띄우지 않는다. 뒤집히는 경우에는 뒤집히면서 튀어 오른다
            if (tardigrade.TryGetComponent(out TardigradeBodyModule body) && body.IsGrounded)
                body.Launch(Vector2.up * bossLiftSpeed);

            tardigrade.HitByBubble(enemyDamage);
        }

        /// <summary>시들어 사라진다.</summary>
        public void Wither()
        {
            enabled = false;
            ParticleSystem.EmissionModule emission = bubbles.emission;
            emission.rateOverTime = 0f;
            Destroy(gameObject, WitherTime);
        }

        private void SetPhase(Phase phase, float duration, float bubbleRate)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
            ParticleSystem.EmissionModule emission = bubbles.emission;
            emission.rateOverTime = bubbleRate;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position + Vector3.up * (columnSize.y * 0.5f), columnSize);
        }
    }
}
