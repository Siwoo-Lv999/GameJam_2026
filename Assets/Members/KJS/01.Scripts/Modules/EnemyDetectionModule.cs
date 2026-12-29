using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemyDetectionModule : MonoModule
    {
        [SerializeField] private LayerMask whatIsTarget;
        private HealthModule _target;
        private Collider2D _body;

        public bool HasTarget => _target != null && !_target.IsDead && _target.gameObject.activeInHierarchy;
        internal HealthModule TargetHealth => _target;
        public Vector2 TargetPosition => _target.transform.position;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _body = owner.GetComponent<Collider2D>();
        }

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

        // 충돌 콜백은 Modules 자식까지 오지 않아서 몸 주변을 직접 검사한다.
        public bool TryGetTouchingTarget(out HealthModule target, float scale = 1f)
        {
            Bounds bounds = _body.bounds;
            return TryGetTargetInBox(bounds.center, (bounds.size + Vector3.one * 0.1f) * scale, 0f, out target);
        }

        public bool TryGetTargetInBox(Vector2 center, Vector2 size, float angle, out HealthModule target) =>
            TryPickTarget(Physics2D.OverlapBoxAll(center, size, angle, whatIsTarget), out target);

        public bool TryGetTargetInCircle(Vector2 center, float radius, out HealthModule target) =>
            TryPickTarget(Physics2D.OverlapCircleAll(center, radius, whatIsTarget), out target);

        private static bool TryPickTarget(Collider2D[] hits, out HealthModule target)
        {
            foreach (Collider2D hit in hits)
                if (hit.TryGetComponent(out target) && !target.IsDead) return true;

            target = null;
            return false;
        }
    }
}
