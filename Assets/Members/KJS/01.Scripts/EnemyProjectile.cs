using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyProjectile : MonoBehaviour
    {
        [SerializeField] private LayerMask whatIsTarget;
        private int _damage;
        private bool _isDone;

        public void Launch(Vector2 velocity, int damage, float lifetime)
        {
            _damage = damage;
            GetComponent<Rigidbody2D>().linearVelocity = velocity;
            Destroy(gameObject, lifetime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // 투사체도 Enemy 레이어라서 적과 다른 투사체는 그냥 지나간다.
            int layer = other.gameObject.layer;
            if (_isDone || layer == gameObject.layer) return;

            bool isTarget = (whatIsTarget & (1 << layer)) != 0;
            if (isTarget && other.TryGetComponent(out HealthModule health))
                health.CastDamage(_damage);
            else if (other.isTrigger)
                return;

            _isDone = true;
            Destroy(gameObject);
        }
    }
}
