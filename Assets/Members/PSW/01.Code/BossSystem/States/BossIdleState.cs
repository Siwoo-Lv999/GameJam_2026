using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.States
{
    /// <summary>제자리 근처를 천천히 돌다가, 타겟이 있으면 추적을 시작한다.</summary>
    public class BossIdleState : BossState
    {
        private const float IdleTime = 1.5f;
        private const float IdleSpeed = 0.5f;

        private float _endTime;

        public BossIdleState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        public override void Enter()
        {
            _endTime = Time.time + IdleTime;
            _move.SpeedMultiplier = IdleSpeed;
        }

        protected override void OnUpdate()
        {
            // 항상 왼쪽 90도를 바라보게 해서 원을 그린다
            _move.SetDirection(Vector2.Perpendicular(_move.HeadDirection));

            if (_boss.Target != null && Time.time >= _endTime)
                _boss.ChangeState(BossStateType.Chase);
        }

        public override void Exit() => _move.SpeedMultiplier = 1f;
    }
}
