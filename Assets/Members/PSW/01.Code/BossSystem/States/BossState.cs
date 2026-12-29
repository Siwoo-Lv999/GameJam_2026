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

        /// <summary>chance 확률로 바로 돌진한다. 돌진하면 true.</summary>
        protected bool TryFollowCharge(float chance)
        {
            if (_boss.Target == null || Random.value >= chance) return false;

            _boss.GetModule<PatternModule>().MarkUsed(BossStateType.Charge);
            _boss.ChangeState(BossStateType.Charge);
            return true;
        }
    }
}
