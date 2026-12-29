using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    /// <summary>여러 촉수가 시간차를 두고 각자 플레이어를 조준해 찌른다.</summary>
    public class HydraStabState : HydraState
    {
        private readonly HydraStabStateSO _data;

        private int _remainCount;
        private float _nextTime;

        public HydraStabState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as HydraStabStateSO;
            Debug.Assert(_data != null, "Stab 상태에는 HydraStabStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _remainCount = _data.count;
            _nextTime = Time.time;
        }

        protected override void OnUpdate()
        {
            if (_boss.Target == null)
            {
                _boss.ChangeState(BossStateType.Idle);
                return;
            }

            if (_remainCount > 0)
                TryStab();
            else if (!_body.IsAllIdle)
                _nextTime = Time.time + _data.recoverTime;
            else if (Time.time >= _nextTime)
                _boss.ChangeState(BossStateType.Idle);
        }

        private void TryStab()
        {
            if (Time.time < _nextTime) return;

            HydraTentacle tentacle = _body.FindTentacle(_boss.Target.position);
            if (tentacle == null) return;

            tentacle.Stab(_data.stab, _boss.Target);
            _remainCount--;
            _nextTime = Time.time + _data.interval;
        }
    }
}
