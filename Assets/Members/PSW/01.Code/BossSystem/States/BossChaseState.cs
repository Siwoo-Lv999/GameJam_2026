using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.States
{
    /// <summary>타겟에게 다가가 그대로 지나친 뒤, 멀어지면 다시 돌아온다.</summary>
    public class BossChaseState : BossState
    {
        // PassDistance가 회전 반경(이동속도 / 회전속도)보다 작으면 타겟 주위를 계속 맴돌 수 있다
        private const float PassDistance = 3f;
        private const float ReturnDistance = 7f;

        private bool _isPassing;
        private float _attackTime;
        private BossPattern _nextPattern;

        private readonly PatternModule _pattern;

        public BossChaseState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _pattern = _boss.GetModule<PatternModule>();
        }

        public override void Enter()
        {
            _isPassing = false;
            _attackTime = Time.time + _pattern.AttackInterval;
            _nextPattern = _pattern.PickNext();
        }

        protected override void OnUpdate()
        {
            if (_boss.Target == null)
            {
                _boss.ChangeState(BossStateType.Idle);
                return;
            }

            Vector2 toTarget = (Vector2)_boss.Target.position - _move.HeadPosition;
            float distance = toTarget.magnitude;

            if (_isPassing)
            {
                if (distance >= ReturnDistance)
                    _isPassing = false;
                return;
            }

            if (Time.time >= _attackTime && _nextPattern.IsInRange(distance))
            {
                _boss.ChangeState(_nextPattern.state);
                return;
            }

            _move.SetDirection(toTarget);

            if (distance <= PassDistance)
                _isPassing = true;
        }
    }
}
