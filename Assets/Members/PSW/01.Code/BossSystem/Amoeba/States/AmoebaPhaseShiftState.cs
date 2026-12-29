using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba.States
{
    /// <summary>체력이 바닥나면 공격을 멈추고 강제로 모인다. 다 모여 떨고 나면 2페이즈 보스에게 넘긴다.</summary>
    public class AmoebaPhaseShiftState : AmoebaState
    {
        private readonly AmoebaPhaseShiftStateSO _data;

        private enum Phase { Join, Shake }

        private Phase _phase;
        private float _phaseEndTime;

        public AmoebaPhaseShiftState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as AmoebaPhaseShiftStateSO;
            Debug.Assert(_data != null, "PhaseShift 상태에는 AmoebaPhaseShiftStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _phase = Phase.Join;
            _colony.Join(_data.joinTime);
        }

        protected override void OnUpdate()
        {
            switch (_phase)
            {
                case Phase.Join:
                    if (!_colony.HasArrived) return;
                    _colony.Tighten();
                    _colony.Warn(_data.shakeColor, _data.shakeTime);
                    _phase = Phase.Shake;
                    _phaseEndTime = Time.time + _data.shakeTime;
                    break;
                case Phase.Shake:
                    _colony.Squash(0.06f);
                    if (Time.time >= _phaseEndTime)
                        _colony.StartNextPhase();
                    break;
            }
        }
    }
}
