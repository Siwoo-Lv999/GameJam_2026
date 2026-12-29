using _LumenLib.FsmSystem.Runtime;
using Members.KJS._01.Scripts.Modules;
using UnityEngine;
using UnityEngine.Scripting;

namespace Members.KJS._01.Scripts.States
{
    public class EnemyAttackState : EnemyState
    {
        private bool _executed;
        private bool _recovering;
        private float _nextTime;
        private float _hopAt;

        [Preserve]
        public EnemyAttackState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        public override void Enter()
        {
            base.Enter();
            Vector2 target = _detection.HasTarget ? _detection.TargetPosition : (Vector2)_owner.transform.position;
            _movement.Stop();
            _movement.LookAt(target);

            _attack.Begin(target);
            if (_attack.Data.windup > 0f)
                EnemySfx.Play(EnemySfx.Cue.Charge, _owner.transform.position);
            _executed = false;
            _recovering = false;
            _nextTime = Time.time + _attack.Data.windup;
            _hopAt = float.PositiveInfinity;
            if (_movement is not EnemyGroundMovementModule ground) return;

            switch (_attack)
            {
                case EnemyDashAttackModule:
                    _hopAt = _nextTime - .16f;
                    break;
                case EnemyCurrentAttackModule:
                case EnemyStompAttackModule { IsVolley: true }:
                    _hopAt = _nextTime - .28f;
                    break;
                case EnemyNetAttackModule:
                case EnemyStompAttackModule:
                    // Net and shockwave sample the floor at execution. Land during windup.
                    float flight = Mathf.Max(0, _attack.Data.windup-.09f);
                    ground.AttackHop(Mathf.Min(.30f, ground.Gravity*flight*flight/8f));
                    break;
            }
        }

        protected override void OnUpdate()
        {
            if (_attack.MovesWhileAttacking && _detection.HasTarget)
                _attack.MoveInRange(_detection.TargetPosition);

            if (Time.time >= _hopAt && _movement is EnemyGroundMovementModule ground)
            {
                _hopAt = float.PositiveInfinity;
                ground.AttackHop(_attack is EnemyDashAttackModule ? .55f : .42f);
            }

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
