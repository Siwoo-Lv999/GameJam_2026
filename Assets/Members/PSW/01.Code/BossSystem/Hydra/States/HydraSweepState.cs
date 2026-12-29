using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    /// <summary>긴 촉수 하나를 치켜들었다가 바닥 전체를 휩쓴다. 끝부분을 점프로 넘어 피한다.</summary>
    public class HydraSweepState : HydraState
    {
        private readonly HydraSweepStateSO _data;

        private float _endTime;

        public HydraSweepState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as HydraSweepStateSO;
            Debug.Assert(_data != null, "Sweep 상태에는 HydraSweepStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _endTime = Time.time + _data.recoverTime;

            // 플레이어가 있는 쪽에서 시작해 반대쪽까지 바닥을 쓴다
            float side = _boss.Target != null && _boss.Target.position.x < _body.FootPosition.x ? -1f : 1f;
            Vector2 start = _body.GetSidePoint(side, _data.sweep.range);
            Vector2 end = _body.GetSidePoint(-side, _data.sweep.range);
            _body.FindTentacle(start)?.Sweep(_data.sweep, start, end);
        }

        protected override void OnUpdate()
        {
            if (!_body.IsAllIdle)
                _endTime = Time.time + _data.recoverTime;
            else if (Time.time >= _endTime)
                _boss.ChangeState(BossStateType.Idle);
        }
    }
}
