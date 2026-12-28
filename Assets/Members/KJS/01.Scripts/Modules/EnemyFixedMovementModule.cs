using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 제자리에 고정된 적. 밀려도 움직이지 않고 방향만 바꾼다.
    public class EnemyFixedMovementModule : EnemyMovementModule
    {
        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _rigidbody.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        public override void Patrol() { }

        public override void MoveTo(Vector2 target) => LookAt(target);

        public override void KeepDistance(Vector2 target, float distance) => LookAt(target);

        protected override void ApplyVelocity() { }
    }
}
