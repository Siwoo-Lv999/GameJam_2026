using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    // 피해 없이 닿은 플레이어를 위로 띄우고 터지는 방울
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyBubble : MonoBehaviour
    {
        [SerializeField] private LayerMask whatIsTarget;

        private float _liftSpeed;
        private bool _isDone;
        private SpriteRenderer _surface;
        private Vector2 _size;
        private float _born, _next;
        private static readonly Color Foam = new Color32(121,241,255,255);

        private void Update()
        {
            if (!_surface || _isDone) return;
            float age = Time.time - _born;
            float wave = .07f * Mathf.Sin(age*13) + .16f * Mathf.Max(0,1-age/.16f);
            _surface.size = Vector2.Scale(_size,new Vector2(1-wave,1+wave));
            if (Time.time < _next) return;
            _next = Time.time + .19f;
            Modules.CombatParticles.Instance.Trace(transform.position,
                new Vector2(.23f*Mathf.Sin(age*17),.66f),Foam,.14f,true);
        }

        public void Release(Vector2 velocity, float liftSpeed, float lifetime)
        {
            _liftSpeed = liftSpeed;
            _surface = GetComponent<SpriteRenderer>();
            if (_surface) _size = _surface.size;
            _born = Time.time;
            GetComponent<Rigidbody2D>().linearVelocity = velocity;
            Destroy(gameObject, lifetime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            int layer = other.gameObject.layer;
            if (_isDone || layer == gameObject.layer) return;

            bool isTarget = (whatIsTarget & (1 << layer)) != 0;
            if (isTarget && other.TryGetComponent(out HealthModule player))
                PlayerEffects.Get(player).Launch(new Vector2(other.attachedRigidbody.linearVelocityX, _liftSpeed));
            else if (other.isTrigger)
                return;

            _isDone = true;
            Modules.CombatParticles.Instance.Pulse(transform.position,Foam,1.45f);
            Modules.CombatParticles.Instance.Splash(transform.position, Vector2.up,Foam,7);
            Destroy(gameObject);
        }
    }
}
