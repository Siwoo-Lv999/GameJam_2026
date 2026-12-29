using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba.States
{
    public abstract class AmoebaState : AbstractState
    {
        protected readonly Boss _boss;
        protected readonly AmoebaColonyModule _colony;

        protected AmoebaState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _boss = owner.GetComponent<Boss>();
            _colony = _boss.GetModule<AmoebaColonyModule>();
        }

        // 도중에 끊겨도 뻗은 위족이 남지 않게 한다
        public override void Exit() => _colony.CancelAttack();
    }
}
