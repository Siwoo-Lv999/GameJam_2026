using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 닿는 순간 한 번만 피해를 주는 공격. 기본 판정은 몸이고, 다른 모양이면 FindHitTarget을 바꾼다.
    public abstract class EnemyBodyAttackModule : EnemyAttackModule
    {
        private bool _hasHit;
        private bool _isFinished;

        public override bool IsFinished => _isFinished;

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            _hasHit = false;
            _isFinished = false;
        }

        public override void End()
        {
            base.End();
            _movement.Stop();
        }

        protected virtual bool FindHitTarget(out HealthModule target) => _detection.TryGetTouchingTarget(out target);

        protected void Finish()
        {
            _isFinished = true;
            CanBeParried = false;
            _movement.Stop();
        }

        // 연속 공격에서 다음 한 번을 다시 맞힐 수 있게 한다.
        protected void ResetHit()
        {
            _hasHit = false;
            CanBeParried = Data.canBeParried;
        }

        protected bool TryHit() => TryHit(out _);

        protected bool TryHit(out HealthModule target)
        {
            target = null;
            if (_hasHit || !FindHitTarget(out target)) return false;

            _hasHit = true;
            CanBeParried = false;
            target.CastDamage(_enemy.Info.damage);
            return true;
        }
    }
}
