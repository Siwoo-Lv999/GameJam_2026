using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.States
{
    public abstract class BossState : AbstractState
    {
        protected readonly Boss _boss;
        protected readonly WormMoveModule _move;

        protected BossState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _boss = owner.GetComponent<Boss>();
            _move = _boss.GetModule<WormMoveModule>();
        }
    }
}
