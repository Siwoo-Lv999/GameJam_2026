using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet.States
{
    public abstract class TrumpetState : AbstractState
    {
        protected readonly Boss _boss;
        protected readonly TrumpetBodyModule _body;
        protected readonly WarningModule _warning;

        private readonly TrumpetHealthModule _health;
        private readonly ComboModule _combo;

        protected TrumpetState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _boss = owner.GetComponent<Boss>();
            _body = _boss.GetModule<TrumpetBodyModule>();
            _warning = _boss.GetModule<WarningModule>();
            _health = owner.GetComponent<TrumpetHealthModule>();
            _combo = _boss.GetModule<ComboModule>();
        }

        protected void AimAtTarget()
        {
            if (_boss.Target != null)
                _body.AimAt(_boss.Target.position);
        }

        /// <summary>확률에 따라 바로 다음 공격으로 넘어간다. 넘어갔으면 true.</summary>
        protected bool TryCombo() => _combo.TryCombo();

        protected void SetInvincible(bool isInvincible) => _health.IsInvincible = isInvincible;

        // 도중에 끊겨도 원래 모습으로 돌려놓는다
        public override void Exit()
        {
            _warning.Stop();
            SetInvincible(false);
            _body.SetFaded(false);
            _body.SetStretch(1f, 3f);
            _body.SetStraight(false);
            _body.TurnMultiplier = 1f;
            _body.SwayMultiplier = 1f;
        }
    }
}
