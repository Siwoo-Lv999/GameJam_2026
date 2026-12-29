using System.Collections.Generic;
using _LumenLib.PoolingSystem.Runtime;
using Members.KJS._01.Scripts.Modules;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    public sealed class SpirulinaOrb : PoolingObject
    {
        [SerializeField] private LayerMask whatIsTarget;
        [SerializeField] private Transform visual;
        public Sprite Icon => visual.GetComponent<SpriteRenderer>().sprite;
        private HashSet<HealthModule> _wave;
        private int _damage;
        private float _rotation, _expire, _nextBubble;
        private bool _spent;
        private static readonly Color Mint = new Color32(40, 236, 199, 255);

        public override void Init() => _spent = false;

        public void Launch(Vector2 velocity, int damage, float life, HashSet<HealthModule> wave, float rotation)
        {
            EnemySfx.Play(EnemySfx.Cue.Shot, transform.position);
            GetComponent<Rigidbody2D>().linearVelocity = velocity;
            _damage = damage;
            _wave = wave;
            _rotation = rotation;
            _expire = Time.time + life;
            _nextBubble = Time.time + .12f;
        }

        private void Update()
        {
            if (_spent) return;
            visual.Rotate(0, 0, _rotation * Time.deltaTime);
            if (Time.time >= _expire) Pop();
            else if (Time.time >= _nextBubble)
            {
                CombatParticles.Instance.MintTrail(transform.position);
                _nextBubble = Time.time + .16f;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_spent || other.gameObject.layer == gameObject.layer) return;
            if ((whatIsTarget.value & (1 << other.gameObject.layer)) != 0 &&
                other.TryGetComponent(out HealthModule health))
            {
                // All projectiles from a single ring share this set.
                if (_wave.Add(health)) health.CastDamage(_damage);
            }
            else if (other.isTrigger) return;
            Pop();
        }

        private void Pop()
        {
            _spent = true;
            CombatParticles.Instance.Splash(transform.position, Vector2.zero, Mint, 3);
            ReturnToPool();
        }
    }
}
