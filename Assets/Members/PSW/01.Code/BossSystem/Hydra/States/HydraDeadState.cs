using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    /// <summary>힘이 빠져 축 늘어진 뒤 터진다.</summary>
    public class HydraDeadState : HydraState
    {
        private readonly BossDeadStateSO _data;
        private readonly BossBurstModule _burst;

        private float _burstTime;

        public HydraDeadState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossDeadStateSO;
            Debug.Assert(_data != null, "Dead 상태에는 BossDeadStateSO를 넣어야 한다.");

            _burst = _boss.GetModule<BossBurstModule>();
        }

        public override void Enter()
        {
            BossSfx.Play(BossSound.HyDeath);
            _body.GoLimp();
            _burstTime = Time.time + _data.stopTime;
        }

        protected override void OnUpdate()
        {
            if (Time.time < _burstTime) return;

            _burst.Burst();
            Object.Destroy(_owner);
        }
    }
}
