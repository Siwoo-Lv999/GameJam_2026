using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba.States
{
    /// <summary>주변 아메바가 전부 꼭짓점으로 물러나면 공격을 멈춘다. 가운데 아메바의 몸이 다 감싸이면 2페이즈 보스에게 넘긴다.</summary>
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
                    BossSfx.Play(BossSound.CoMerge);
                    BossSfx.Play(BossSound.CoDissolve);
                    _colony.Warn(_data.shakeColor, _data.shakeTime);
                    _phase = Phase.Shake;
                    _phaseEndTime = Time.time + _data.shakeTime;
                    break;
                case Phase.Shake:
                    _colony.Squash(0.06f);

                    float progress = 1f - (_phaseEndTime - Time.time) / Mathf.Max(_data.shakeTime, 0.01f);
                    _colony.Core.SetShift(Mathf.Clamp01(progress) * AmoebaCell.WrapProgress);
                    if (progress >= 1f)
                        _colony.StartNextPhase();
                    break;
            }
        }
    }
}
