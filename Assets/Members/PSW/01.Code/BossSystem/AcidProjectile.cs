using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>보스가 뱉는 산성 방울. 곧게 또는 포물선으로 날아가다 플레이어나 땅에 닿으면 터진다.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(AttackModule))]
    public class AcidProjectile : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private ParticleSystem splash;
        [SerializeField] private LayerMask whatIsGround;
        [SerializeField] private float groundRadius = 0.25f;
        [SerializeField] private float lifeTime = 4f;

        private Rigidbody2D _rigid;
        private AttackModule _attack;

        private int _damage;
        private float _gravity;
        private float _endTime;
        private bool _hasLeftGround;
        private bool _isBurst;

        private void Awake()
        {
            _rigid = GetComponent<Rigidbody2D>();
            _attack = GetComponent<AttackModule>();
        }

        public void Shoot(Vector2 velocity, int damage, float gravity = 0f)
        {
            _damage = damage;
            _gravity = gravity;
            _endTime = Time.time + lifeTime;
            _rigid.linearVelocity = velocity;
        }

        private void FixedUpdate()
        {
            if (_isBurst) return;

            _rigid.linearVelocity += Vector2.down * (_gravity * Time.fixedDeltaTime);

            if (_attack.TryAttack(_rigid.position, _damage) || IsGroundHit() || Time.time >= _endTime)
                Burst();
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
            Destroy(gameObject, splash.main.startLifetime.constantMax);
        }
    }
}
