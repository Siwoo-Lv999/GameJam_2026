using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade.States
{
    /// <summary>다가가면서 앞발을 연달아 내려찍는다. 찍을 때마다 양쪽으로 충격파가 퍼지고, 다 찍으면 바로 돌진한다.</summary>
    public class TardigradeStompState : TardigradeState
    {
        private enum Phase { Raise, Down, Recover }

        private readonly TardigradeStompStateSO _data;
        private readonly StompModule _stomp;
        private readonly PatternModule _pattern;

        private Phase _phase;
        private float _phaseEndTime;
        private int _leftCount;

        public TardigradeStompState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TardigradeStompStateSO;
            Debug.Assert(_data != null, "Stomp 상태에는 TardigradeStompStateSO를 넣어야 한다.");

            _stomp = _boss.GetModule<StompModule>();
            _pattern = _boss.GetModule<PatternModule>();
        }

        public override void Enter()
        {
            _leftCount = _data.count;
            Raise();
        }

        protected override void OnUpdate()
        {
            if (Time.time < _phaseEndTime) return;

            switch (_phase)
            {
                case Phase.Raise:
                    if (_body.IsGrounded) Stomp();
                    break;
                case Phase.Down:
                    if (_leftCount > 0) Raise();
                    else if (_boss.Target != null) FollowCharge();
                    else Recover();
                    break;
                case Phase.Recover:
                    _boss.ChangeState(BossStateType.Idle);
                    break;
            }
        }

        private void Raise()
        {
            SetPhase(Phase.Raise, _data.raiseTime);
            FaceTarget();
            _body.Walk(_data.walkSpeed * _body.Facing);
            _body.Play(TardigradeClip.StompReady, _data.raiseTime);
            _body.SetTilt(_data.raiseAngle);
            _body.Warn(_data.warningColor, _data.raiseTime);
        }

        private void Stomp()
        {
            SetPhase(Phase.Down, _data.downTime);
            _leftCount--;
            _body.Stop();
            _body.SetTilt(0f);
            _body.Play(TardigradeClip.Stomp, _data.downTime);
            _stomp.Stomp();
            BossSfx.Play(BossSound.TdStomp);
        }

        private void FollowCharge()
        {
            _pattern.MarkUsed(BossStateType.Charge);
            _boss.ChangeState(BossStateType.Charge);
        }

        private void Recover()
        {
            SetPhase(Phase.Recover, _data.recoverTime);
            _body.Play(TardigradeClip.Idle);
        }

        private void SetPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
        }
    }
}
