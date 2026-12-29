using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan.States
{
    public abstract class TupanState : AbstractState
    {
        protected readonly Boss _boss;
        protected readonly TupanBodyModule _body;

        protected TupanState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _boss = owner.GetComponent<Boss>();
            _body = _boss.GetModule<TupanBodyModule>();
        }

        // 도중에 끊겨도 뻗은 꼬리가 남지 않게 한다
        public override void Exit()
        {
            _body.Tail.Cancel();
            _body.Stop();
        }
    }
}
