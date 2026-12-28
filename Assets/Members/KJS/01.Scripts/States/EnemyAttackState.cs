using _LumenLib.FsmSystem.Runtime;
using UnityEngine;
using UnityEngine.Scripting;

namespace Members.KJS._01.Scripts.States
{
    public class EnemyAttackState : EnemyState
    {
        private bool _struck;
        private float _nextTime;

        [Preserve]
        public EnemyAttackState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        public override void Enter()
        {
            _movement.Stop();
            if (_detection.HasTarget) _movement.LookAt(_detection.TargetPosition);

            _attack.BeginWindup();
            _struck = false;
            _nextTime = Time.time + Info.attackWindup;
        }

        protected override void OnUpdate()
        {
            if (Time.time < _nextTime) return;

            if (!_struck)
            {
                _struck = true;
                _nextTime = Time.time + Info.attackRecovery;
                _attack.Strike();
                return;
            }

            _enemy.ChangeState(EnemyStateType.Chase);
        }

        public override void Exit() => _attack.EndAttack();
    }
}
