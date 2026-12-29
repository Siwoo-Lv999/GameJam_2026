using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemyDetectionModule : MonoModule
    {
        // 벽 뒤로 숨은 대상을 이 시간 동안은 계속 쫓는다.
        private const float MemoryTime = 1.5f;

        [SerializeField] private LayerMask whatIsTarget;
        private readonly RaycastHit2D[] _walls = new RaycastHit2D[1];
        private EnemyMovementModule _movement;
        private HealthModule _target;
        private Collider2D _targetBody;
        private Collider2D _body;
        private float _lastSeenTime;

        public bool HasTarget => _target != null && !_target.IsDead && _target.gameObject.activeInHierarchy;
        internal HealthModule TargetHealth => _target;
        public Vector2 TargetPosition => _target.transform.position;
        /// <summary>대상이 벽에 가려진 지 오래됐는지. CanSeeTarget을 부를 때 갱신된다.</summary>
        public bool HasForgottenTarget => Time.time - _lastSeenTime > MemoryTime;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _body = owner.GetComponent<Collider2D>();
            _movement = owner.GetModule<EnemyMovementModule>();
        }

        public bool FindTarget(float range)
        {
            _target = null;
            float nearest = range * range;

            using var _ = OverlapQuery.Circle(Owner.transform.position, range, whatIsTarget, out List<Collider2D> hits);
            foreach (Collider2D hit in hits)
            {
                if (!hit.TryGetComponent(out HealthModule health) || health.IsDead) continue;

                float distance = ((Vector2)(hit.transform.position - Owner.transform.position)).sqrMagnitude;
                if (distance > nearest || !CanSee(hit)) continue;
                nearest = distance;
                _target = health;
                _targetBody = hit;
                _lastSeenTime = Time.time;
            }

            return _target != null;
        }

        public bool CanSeeTarget()
        {
            if (!HasTarget || !CanSee(_targetBody)) return false;
            _lastSeenTime = Time.time;
            return true;
        }

        // 낮은 턱에 몸이 가려져도 머리가 보이면 본 것으로 친다.
        private bool CanSee(Collider2D target)
        {
            Bounds bounds = target.bounds;
            return IsClear(bounds.center) || IsClear(new Vector2(bounds.center.x, bounds.max.y));
        }

        private bool IsClear(Vector2 point) =>
            Physics2D.Linecast(Owner.transform.position, point, _movement.SolidFilter, _walls) == 0;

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

        public bool TryGetTargetInBox(Vector2 center, Vector2 size, float angle, out HealthModule target)
        {
            using var _ = OverlapQuery.Box(center, size, angle, whatIsTarget, out List<Collider2D> hits);
            return TryPickTarget(hits, out target);
        }

        public bool TryGetTargetInCircle(Vector2 center, float radius, out HealthModule target)
        {
            using var _ = OverlapQuery.Circle(center, radius, whatIsTarget, out List<Collider2D> hits);
            return TryPickTarget(hits, out target);
        }

        private static bool TryPickTarget(List<Collider2D> hits, out HealthModule target)
        {
            foreach (Collider2D hit in hits)
                if (hit.TryGetComponent(out target) && !target.IsDead) return true;

            target = null;
            return false;
        }
    }
}
