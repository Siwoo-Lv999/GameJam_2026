using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemyDetectionModule : MonoModule
    {
        [SerializeField] private LayerMask whatIsTarget;
        private HealthModule _target;

        public bool HasTarget => _target != null && !_target.IsDead && _target.gameObject.activeInHierarchy;
        public Vector2 TargetPosition => _target.transform.position;

        public bool FindTarget(float range)
        {
            _target = null;
            float nearest = range * range;

            foreach (Collider2D hit in Physics2D.OverlapCircleAll(Owner.transform.position, range, whatIsTarget))
            {
                if (!hit.TryGetComponent(out HealthModule health) || health.IsDead) continue;

                float distance = ((Vector2)(hit.transform.position - Owner.transform.position)).sqrMagnitude;
                if (distance > nearest) continue;
                nearest = distance;
                _target = health;
            }

            return _target != null;
        }

        public bool IsTargetInRange(float range)
        {
            if (!HasTarget) return false;
            return (TargetPosition - (Vector2)Owner.transform.position).sqrMagnitude <= range * range;
        }
    }
}
