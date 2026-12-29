using _LumenLib.FsmSystem.Runtime;
using UnityEngine;
using UnityEngine.Scripting;

namespace Members.KJS._01.Scripts.States
{
    public class EnemyChaseState : EnemyState
    {
        [Preserve]
        public EnemyChaseState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        protected override void OnUpdate()
        {
            bool canSee = _detection.CanSeeTarget();
            if (_detection.HasForgottenTarget || !_detection.IsTargetInRange(Mathf.Max(Info.loseRange, Info.detectRange)))
            {
                _enemy.ChangeState(EnemyStateType.Idle);
                return;
            }

            Vector2 target = _detection.TargetPosition;
            if (_attack == null || !canSee || !CanReach())
            {
                _movement.MoveTo(target);
                return;
            }

            _attack.MoveInRange(target);
            if (_attack.IsReady)
                _enemy.ChangeState(EnemyStateType.Attack);
        }

        public override void Exit() => _movement.Stop();

        // 몸집이 크면 맞닿아도 중심 거리가 사거리보다 멀 수 있다.
        private bool CanReach() =>
            _detection.IsTargetInRange(_attack.Data.attackRange) || _detection.TryGetTouchingTarget(out _);
    }
}
