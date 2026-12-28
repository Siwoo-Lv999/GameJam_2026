using _LumenLib.FsmSystem.Runtime;
using UnityEngine;
using UnityEngine.Scripting;

namespace Members.KJS._01.Scripts.States
{
    public class EnemyDeadState : EnemyState
    {
        [Preserve]
        public EnemyDeadState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        public override void Enter()
        {
            base.Enter();
            _movement.DisablePhysics();
            Object.Destroy(_enemy.gameObject, Info.deadDelay);
        }
    }
}
