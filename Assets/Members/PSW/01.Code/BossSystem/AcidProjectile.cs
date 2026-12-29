using System;
using _LumenLib.PoolingSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>보스가 뱉는 산성 방울. 곧게 또는 포물선으로 날아가다 플레이어나 땅에 닿으면 터진다.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(AttackModule))]
    public class AcidProjectile : PoolingObject
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private ParticleSystem splash;
        [Tooltip("날아가는 동안 둘레를 비춘다. 터지면 방울이 튀는 동안 꺼진다")]
        [SerializeField] private Light2D glow;
        [SerializeField] private LayerMask whatIsGround;
        [SerializeField] private float groundRadius = 0.25f;
        [SerializeField] private float lifeTime = 4f;

        private Rigidbody2D _rigid;
        private AttackModule _attack;

        private int _damage;
        private float _gravity;
        private float _endTime;
        private float _glowIntensity;
        private float _glowFadeSpeed;
        private bool _hasLeftGround;
        private bool _isBurst;
        private BossSound _hitSound;
        private BossSound _wallSound;
        private Action<HealthModule, Vector2> _onHit;

        private void Awake()
        {
            _rigid = GetComponent<Rigidbody2D>();
            _attack = GetComponent<AttackModule>();
            _onHit = (_, _) => BossSfx.PlayHit(_hitSound);
            _glowIntensity = glow.intensity;
        }

        public override void Init()
        {
            _isBurst = false;
            _hasLeftGround = false;
            visual.enabled = true;
            glow.intensity = _glowIntensity;
            splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        /// <summary>isAcid면 맞거나 터질 때 산성 소리가 난다.</summary>
        public void Shoot(Vector2 velocity, int damage, float gravity = 0f, bool isAcid = false)
        {
            _hitSound = isAcid ? BossSound.TaAcidHit : BossSound.CommonProjHit;
            _wallSound = isAcid ? BossSound.TaAcidWall : BossSound.CommonProjWall;
            _damage = damage;
            _gravity = gravity;
            _endTime = Time.time + lifeTime;
            _rigid.linearVelocity = velocity;
        }

        private void FixedUpdate()
        {
            if (_isBurst) return;

            _rigid.linearVelocity += Vector2.down * (_gravity * Time.fixedDeltaTime);

            if (_attack.TryAttack(_rigid.position, _damage, _onHit))
            {
                Burst();
            }
            else if (IsGroundHit())
            {
                BossSfx.Play(_wallSound);
                Burst();
            }
            else if (Time.time >= _endTime)
            {
                Burst();
            }
        }

        private void Update()
        {
            if (!_isBurst) return;

            glow.intensity = Mathf.MoveTowards(glow.intensity, 0f, _glowFadeSpeed * Time.deltaTime);
            if (Time.time >= _endTime) ReturnToPool();
        }

        // 보스는 발판을 통과하므로, 발판 안에서 뱉은 방울은 일단 빠져나온 뒤부터 땅에 막힌다
        private bool IsGroundHit()
        {
            bool isInGround = Physics2D.OverlapCircle(_rigid.position, groundRadius, whatIsGround);
            if (!isInGround)
                _hasLeftGround = true;

            return isInGround && _hasLeftGround;
        }

        private void Burst()
        {
            _isBurst = true;
            _rigid.linearVelocity = Vector2.zero;
            visual.enabled = false;
            splash.Play();

            float splashTime = splash.main.startLifetime.constantMax;
            _glowFadeSpeed = glow.intensity / splashTime;
            _endTime = Time.time + splashTime;
        }
    }
}
