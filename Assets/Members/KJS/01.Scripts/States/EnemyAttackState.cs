using _LumenLib.FsmSystem.Runtime;
using Members.KJS._01.Scripts.Modules;
using UnityEngine;
using UnityEngine.Scripting;

namespace Members.KJS._01.Scripts.States
{
    public class EnemyAttackState : EnemyState
    {
        // 준비 동작이 이만큼 지나면 맞아도 끊기지 않는다.
        private const float CommitRate = 0.5f;

        private float _commitTime;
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

            _attack.HasExecuted = false;
            _attack.Begin(target);
            _recovering = false;
            _nextTime = Time.time + _attack.Data.windup;
            _commitTime = Time.time + _attack.Data.windup * CommitRate;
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

            _attack.IsCommitted = !_recovering && Time.time >= _commitTime;
            if (Time.time < _nextTime) return;

            if (_recovering)
            {
                _enemy.ChangeState(EnemyStateType.Chase);
                return;
            }

            if (!_attack.HasExecuted)
            {
                _attack.HasExecuted = true;
                _attack.Execute();
            }
            else
            {
                _attack.Tick();
            }

            if (!_attack.IsFinished) return;
            _recovering = true;
            _attack.IsCommitted = false;
            _nextTime = Time.time + _attack.Data.recovery;
        }

        public override void Exit() => _attack.End();
    }
}
