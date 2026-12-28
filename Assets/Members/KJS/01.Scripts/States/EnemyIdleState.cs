using _LumenLib.FsmSystem.Runtime;
using UnityEngine;
using UnityEngine.Scripting;

namespace Members.KJS._01.Scripts.States
{
    public class EnemyIdleState : EnemyState
    {
        [Preserve]
        public EnemyIdleState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        public override void Enter()
        {
            base.Enter();
            _movement.Stop();
        }

        protected override void OnUpdate()
        {
            if (_detection.FindTarget(Info.detectRange))
                _enemy.ChangeState(EnemyStateType.Chase);
            else
                _movement.Patrol();
        }
    }
}
