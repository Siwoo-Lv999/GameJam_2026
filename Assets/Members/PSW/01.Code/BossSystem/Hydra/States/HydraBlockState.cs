using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    /// <summary>Close the enclosure, then strike from alternating sides and corners.</summary>
    public class HydraBlockState : HydraState
    {
        private readonly HydraBlockStateSO _data;

        private int _remaining;
        private float _next;

        public HydraBlockState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as HydraBlockStateSO;
            Debug.Assert(_data != null, "Block 상태에는 HydraBlockStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _remaining = _data.attackCount;
            _next = Time.time + _data.attackDelay;
            if (_boss.Target) _body.Arena.Enclose(_boss.Target, _data);
        }

        protected override void OnUpdate()
        {
            if (!_boss.Target)
            {
                _boss.ChangeState(BossStateType.Idle);
                return;
            }
            if (_remaining > 0)
            {
                if (Time.time < _next) return;
                if (!_body.Arena.TryCageStrike(_boss.Target.position, _data.attack, _data.attackCount - _remaining)) return;
                _remaining--;
                _next = Time.time + _data.attackInterval;
            }
            else if (_body.Arena.Busy) _next = Time.time + _data.recoverTime;
            else if (Time.time >= _next) _boss.ChangeState(BossStateType.Idle);
        }
    }
}
