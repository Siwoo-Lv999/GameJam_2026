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
            if (!_detection.IsTargetInRange(Mathf.Max(Info.loseRange, Info.detectRange)))
            {
                _enemy.ChangeState(EnemyStateType.Idle);
                return;
            }

            Vector2 target = _detection.TargetPosition;
            if (!_detection.IsTargetInRange(Info.attackRange))
            {
                _movement.MoveTo(target);
                return;
            }

            _movement.Stop();
            _movement.LookAt(target);
            if (_attack.IsReady)
                _enemy.ChangeState(EnemyStateType.Attack);
        }

        public override void Exit() => _movement.Stop();
    }
}
