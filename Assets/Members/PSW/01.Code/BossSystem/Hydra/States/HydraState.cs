using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    public abstract class HydraState : AbstractState
    {
        protected readonly Boss _boss;
        protected readonly HydraBodyModule _body;

        protected HydraState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _boss = owner.GetComponent<Boss>();
            _body = _boss.GetModule<HydraBodyModule>();
        }

        // 도중에 끊겨도 뻗은 촉수가 남지 않게 한다
        public override void Exit() => _body.CancelAll();
    }
}
