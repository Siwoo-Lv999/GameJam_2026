using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet.States
{
    public abstract class TrumpetState : AbstractState
    {
        protected readonly Boss _boss;
        protected readonly TrumpetBodyModule _body;
        protected readonly WarningModule _warning;

        protected TrumpetState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _boss = owner.GetComponent<Boss>();
            _body = _boss.GetModule<TrumpetBodyModule>();
            _warning = _boss.GetModule<WarningModule>();
        }

        protected void AimAtTarget()
        {
            if (_boss.Target != null)
                _body.AimAt(_boss.Target.position);
        }

        // 도중에 끊겨도 원래 모습으로 돌려놓는다
        public override void Exit()
        {
            _warning.Stop();
            _body.SetStretch(1f, 3f);
            _body.SetStraight(false);
            _body.TurnMultiplier = 1f;
            _body.SwayMultiplier = 1f;
        }
    }
}
