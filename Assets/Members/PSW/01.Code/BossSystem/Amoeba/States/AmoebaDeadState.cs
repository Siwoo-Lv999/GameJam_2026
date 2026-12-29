using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba.States
{
    /// <summary>남은 아메바들이 함께 터진다.</summary>
    public class AmoebaDeadState : AmoebaState
    {
        private readonly BossDeadStateSO _data;
        private readonly BossBurstModule _burst;

        private float _burstTime;

        public AmoebaDeadState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossDeadStateSO;
            Debug.Assert(_data != null, "Dead 상태에는 BossDeadStateSO를 넣어야 한다.");

            _burst = _boss.GetModule<BossBurstModule>();
        }

        public override void Enter() => _burstTime = Time.time + _data.stopTime;

        protected override void OnUpdate()
        {
            if (Time.time < _burstTime) return;

            _burst.Burst();
            Object.Destroy(_owner);
        }
    }
}
