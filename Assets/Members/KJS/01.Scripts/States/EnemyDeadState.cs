using _LumenLib.FsmSystem.Runtime;
using UnityEngine;
using UnityEngine.Scripting;

namespace Members.KJS._01.Scripts.States
{
    public class EnemyDeadState : EnemyState
    {
        private float _endTime;
        private bool _isRemoved;

        [Preserve]
        public EnemyDeadState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        public override void Enter()
        {
            base.Enter();
            _movement.DisablePhysics();
            _endTime = Time.time + Info.deadDelay;
            _isRemoved = false;
        }

        protected override void OnUpdate()
        {
            if (_isRemoved || Time.time < _endTime) return;
            _isRemoved = true;
            _enemy.Remove();
        }
    }
}
