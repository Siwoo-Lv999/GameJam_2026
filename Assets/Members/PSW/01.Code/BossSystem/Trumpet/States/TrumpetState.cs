using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet.States
{
    public abstract class TrumpetState : AbstractState
    {
        protected readonly Boss _boss;
        protected readonly TrumpetBodyModule _body;
        protected readonly WarningModule _warning;
        // 가장 작은 나팔벌레는 한두 대면 죽어서 무너지지 않는다
        protected readonly StaggerModule _stagger;

        private readonly TrumpetHealthModule _health;
        private readonly ComboModule _combo;
        private readonly RageModule _rage;

        protected TrumpetState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _boss = owner.GetComponent<Boss>();
            _body = _boss.GetModule<TrumpetBodyModule>();
            _warning = _boss.GetModule<WarningModule>();
            _stagger = _boss.GetModule<StaggerModule>();
            _health = owner.GetComponent<TrumpetHealthModule>();
            _combo = _boss.GetModule<ComboModule>();
            _rage = _boss.GetModule<RageModule>();
        }

        /// <summary>분노했으면 기다리는 시간을 줄인다. 플레이어가 때릴 빈틈에는 쓰지 않는다.</summary>
        protected float Hurry(float time) => _rage != null ? time / _rage.Speed : time;

        protected void AimAtTarget()
        {
            if (_boss.Target != null)
                _body.AimAt(_boss.Target.position);
        }

        /// <summary>확률에 따라 바로 다음 공격으로 넘어간다. 넘어갔으면 true.</summary>
        protected bool TryCombo() => _combo.TryCombo();

        /// <summary>입안의 약점을 드러내거나 감춘다.</summary>
        protected void SetExposed(bool isExposed)
        {
            if (_stagger != null) _stagger.SetExposed(isExposed);
        }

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
