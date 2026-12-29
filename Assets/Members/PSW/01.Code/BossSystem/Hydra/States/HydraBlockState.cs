using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    /// <summary>
    /// Pin the sides, then erupt at successive locked player positions.
    /// 촉수가 땅에 박혀 있는 동안 입을 갈고리로 뚫으면 무너진다.
    /// </summary>
    public class HydraBlockState : HydraState
    {
        private readonly HydraBlockStateSO _data;

        private int _remaining;
        private float _next;
        private float _plantTime;

        public HydraBlockState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as HydraBlockStateSO;
            Debug.Assert(_data != null, "Block 상태에는 HydraBlockStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _remaining = _data.attackCount;
            _next = Time.time + _data.attackDelay;
            _plantTime = Time.time + _data.block.aimTime + _data.block.lockTime;
            if (_boss.Target) _body.Arena.Enclose(_boss.Target.position.x, _data);
        }

        protected override void OnUpdate()
        {
            if (!_boss.Target)
            {
                _boss.ChangeState(BossStateType.Idle);
                return;
            }

            SetExposed(Time.time >= _plantTime && Time.time < _plantTime + _data.block.holdTime);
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
