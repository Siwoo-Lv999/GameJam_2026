using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba.States
{
    /// <summary>남은 아메바들이 녹아 사라진다.</summary>
    public class AmoebaDeadState : AmoebaState
    {
        private readonly BossDeadStateSO _data;

        private float _vanishStartTime;

        public AmoebaDeadState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossDeadStateSO;
            Debug.Assert(_data != null, "Dead 상태에는 BossDeadStateSO를 넣어야 한다.");
        }

        public override void Enter() => _vanishStartTime = Time.time + _data.stopTime;

        protected override void OnUpdate()
        {
            float progress = (Time.time - _vanishStartTime) / Mathf.Max(_data.vanishTime, 0.01f);
            _colony.Core.SetMelt(progress);
            for (int i = 0; i < _colony.PetalCount; i++)
                _colony.GetPetal(i).SetMelt(progress);

            if (progress >= 1f)
                Object.Destroy(_owner);
        }
    }
}
