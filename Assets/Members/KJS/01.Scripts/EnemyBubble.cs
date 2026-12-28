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

        public void Release(Vector2 velocity, float liftSpeed, float lifetime)
        {
            _liftSpeed = liftSpeed;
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
            Destroy(gameObject);
        }
    }
}
