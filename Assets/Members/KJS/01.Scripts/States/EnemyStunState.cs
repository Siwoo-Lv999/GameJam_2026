using _LumenLib.FsmSystem.Runtime;
using UnityEngine;
using UnityEngine.Scripting;

namespace Members.KJS._01.Scripts.States
{
    public class EnemyStunState : EnemyState
    {
        private float _endTime;

        [Preserve]
        public EnemyStunState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        public override void Enter()
        {
            base.Enter();
            _movement.Stop();
            _endTime = Time.time + Info.parryStunTime;
        }

        protected override void OnUpdate()
        {
            if (Time.time >= _endTime)
                _enemy.ChangeState(_detection.HasTarget ? EnemyStateType.Chase : EnemyStateType.Idle);
        }
    }
}
