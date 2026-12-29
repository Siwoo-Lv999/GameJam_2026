using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.States
{
    /// <summary>그 자리에 멈춘 뒤 온몸이 터진다. 이미 낳은 미니 촌충은 남는다.</summary>
    public class BossDeadState : BossState
    {
        private readonly BossDeadStateSO _data;
        private readonly BossBurstModule _burst;

        private float _burstTime;

        public BossDeadState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossDeadStateSO;
            Debug.Assert(_data != null, "Dead 상태에는 BossDeadStateSO를 넣어야 한다.");

            _burst = _boss.GetModule<BossBurstModule>();
        }

        public override void Enter()
        {
            BossSfx.Play(BossSound.TaDeath);
            _move.enabled = false;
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
