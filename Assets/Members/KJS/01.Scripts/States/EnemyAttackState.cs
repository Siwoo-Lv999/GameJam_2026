using _LumenLib.FsmSystem.Runtime;
using UnityEngine;
using UnityEngine.Scripting;

namespace Members.KJS._01.Scripts.States
{
    public class EnemyAttackState : EnemyState
    {
        private bool _executed;
        private bool _recovering;
        private float _nextTime;

        [Preserve]
        public EnemyAttackState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        public override void Enter()
        {
            base.Enter();
            Vector2 target = _detection.HasTarget ? _detection.TargetPosition : (Vector2)_owner.transform.position;
            _movement.Stop();
            _movement.LookAt(target);

            _attack.Begin(target);
            _executed = false;
            _recovering = false;
            _nextTime = Time.time + _attack.Data.windup;
        }

        protected override void OnUpdate()
        {
            if (_attack.MovesWhileAttacking && _detection.HasTarget)
                _attack.MoveInRange(_detection.TargetPosition);

            if (Time.time < _nextTime) return;

            if (_recovering)
            {
                _enemy.ChangeState(EnemyStateType.Chase);
                return;
            }

            if (!_executed)
            {
                _executed = true;
                _attack.Execute();
            }
            else
            {
                _attack.Tick();
            }

            if (!_attack.IsFinished) return;
            _recovering = true;
            _nextTime = Time.time + _attack.Data.recovery;
        }

        public override void Exit() => _attack.End();
    }
}
