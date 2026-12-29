using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet.States
{
    /// <summary>예고하며 조준 → 부채꼴 충격파 → 입을 다물고 어지러워함.</summary>
    public class TrumpetRoarState : TrumpetState
    {
        private enum Phase { Warning, Roar, Tired }

        private readonly TrumpetRoarStateSO _data;
        private readonly RoarModule _roar;

        private Phase _phase;
        private float _phaseEndTime;

        public TrumpetRoarState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TrumpetRoarStateSO;
            Debug.Assert(_data != null, "Roar 상태에는 TrumpetRoarStateSO를 넣어야 한다.");

            _roar = _boss.GetModule<RoarModule>();
        }

        public override void Enter()
        {
            float warningTime = Hurry(_data.warningTime);
            SetPhase(Phase.Warning, warningTime);
            _body.Play(TrumpetClip.RoarReady, warningTime);
            _body.TurnMultiplier = 1.5f;
            _body.SwayMultiplier = 0f;
            _warning.Play(_data.warningColor);
        }

        protected override void OnUpdate()
        {
            switch (_phase)
            {
                case Phase.Warning:
                    if (Time.time < _phaseEndTime - _data.aimLockTime)
                        AimAtTarget();
                    if (Time.time >= _phaseEndTime)
                        StartRoar();
                    break;
                case Phase.Roar:
                    if (Time.time >= _phaseEndTime && !TryCombo())
                        StartTired();
                    break;
                case Phase.Tired:
                    if (Time.time >= _phaseEndTime)
                        _boss.ChangeState(BossStateType.Idle);
                    break;
            }
        }

        private void StartRoar()
        {
            _warning.Stop();
            _body.Play(TrumpetClip.Roar);
            _roar.Play(_data.damage);
            BossSfx.Play(BossSound.StRoar);
            _body.TurnMultiplier = 0f;
            SetPhase(Phase.Roar, _data.roarTime);
        }

        private void StartTired()
        {
            _body.Play(TrumpetClip.RoarEnd, _data.closeTime);
            _body.PlayNext(TrumpetClip.Stun);
            BossSfx.Play(BossSound.StStagger);
            SetPhase(Phase.Tired, _data.tiredTime);
        }

        private void SetPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
        }

        public override void Exit()
        {
            base.Exit();
            _roar.Stop();
        }
    }
}
