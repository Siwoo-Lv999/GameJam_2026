using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    /// <summary>Sweep the floor, then force the player above the tide.</summary>
    public class HydraSweepState : HydraState
    {
        private readonly HydraSweepStateSO _data;

        private bool _tide;
        private float _endTime;

        public HydraSweepState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as HydraSweepStateSO;
            Debug.Assert(_data != null, "Sweep 상태에는 HydraSweepStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _tide = false;
            float side = _boss.Target && _boss.Target.position.x < _body.FootPosition.x ? -1f : 1f;
            Vector2 start = _body.GetSidePoint(side, _data.sweep.range);
            Vector2 end = _body.GetSidePoint(-side, _data.sweep.range);
            _body.FindTentacle(start)?.Sweep(_data.sweep, start, end);
        }

        protected override void OnUpdate()
        {
            if (!_boss.Target)
            {
                _boss.ChangeState(BossStateType.Idle);
                return;
            }

            // 모든 촉수가 바닥을 쓰느라 입이 비어 있다
            SetExposed(_tide && _body.Arena.Busy);
            if (!_tide && !_body.IsAllIdle) return;
            if (!_tide)
            {
                _tide = true;
                _body.Arena.Tide(_boss.Target, _data.tideWarning, _data.sweep.damage);
                _endTime = Time.time + _data.recoverTime;
            }
            else if (_body.Arena.Busy) _endTime = Time.time + _data.recoverTime;
            else if (Time.time >= _endTime) _boss.ChangeState(BossStateType.Idle);
        }
    }
}
