using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade.States
{
    /// <summary>다가가면서 앞발을 연달아 내려찍는다. 찍을 때마다 양쪽으로 충격파가 퍼진다.</summary>
    public class TardigradeStompState : TardigradeState
    {
        private enum Phase { Raise, Down, Recover }

        private const int FrontPair = 3;

        private readonly TardigradeStompStateSO _data;
        private readonly StompModule _stomp;

        private Phase _phase;
        private float _phaseEndTime;
        private int _leftCount;

        public TardigradeStompState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TardigradeStompStateSO;
            Debug.Assert(_data != null, "Stomp 상태에는 TardigradeStompStateSO를 넣어야 한다.");

            _stomp = _boss.GetModule<StompModule>();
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
            _body.SetTilt(_data.tilt);
            _body.SetCrouch(0f);
            _body.SwingLegs(FrontPair, 55f, 1f);
            _body.Warn(_data.warningColor, _data.raiseTime);
        }

        private void Stomp()
        {
            SetPhase(Phase.Down, _data.downTime);
            _leftCount--;
            _body.Stop();
            _body.SetTilt(-4f);
            _body.SetCrouch(0.7f);
            _body.SwingLegs(FrontPair, 0f, 1.1f);
            _stomp.Stomp();
        }

        private void Recover()
        {
            SetPhase(Phase.Recover, _data.recoverTime);
            _body.ResetPose();
        }

        private void SetPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
        }
    }
}
