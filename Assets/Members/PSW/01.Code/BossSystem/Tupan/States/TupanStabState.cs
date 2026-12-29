using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan.States
{
    /// <summary>플레이어를 조준해 꼬리를 빠르게 뻗는다. 맞으면 잠시 이동 방향이 반대로 바뀐다.</summary>
    public class TupanStabState : TupanState
    {
        private readonly TupanStabStateSO _data;
        private readonly ReverseModule _reverse;

        private int _remainCount;
        private float _endTime;

        public TupanStabState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TupanStabStateSO;
            Debug.Assert(_data != null, "Stab 상태에는 TupanStabStateSO를 넣어야 한다.");

            _reverse = _boss.GetModule<ReverseModule>();
        }

        public override void Enter()
        {
            _remainCount = _data.count;
            _body.Tail.OnHit += HandleHit;
        }

        protected override void OnUpdate()
        {
            if (!_body.Tail.IsIdle)
            {
                _endTime = Time.time + _data.recoverTime;
                return;
            }

            if (_remainCount > 0 && _boss.Target != null)
            {
                _body.Tail.Stab(_data.stab, _boss.Target);
                _remainCount--;
            }
            else if (Time.time >= _endTime)
                _boss.ChangeState(BossStateType.Idle);
        }

        public override void Exit()
        {
            _body.Tail.OnHit -= HandleHit;
            base.Exit();
        }

        private void HandleHit(HealthModule target) => _reverse.Apply(target, _data.reverseTime);
    }
}
