using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    /// <summary>힘이 빠져 축 늘어진 뒤 가늘어지며 사라진다.</summary>
    public class HydraDeadState : HydraState
    {
        private readonly BossDeadStateSO _data;

        private float _vanishStartTime;

        public HydraDeadState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossDeadStateSO;
            Debug.Assert(_data != null, "Dead 상태에는 BossDeadStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _body.GoLimp();
            _vanishStartTime = Time.time + _data.stopTime;
        }

        protected override void OnUpdate()
        {
            float progress = (Time.time - _vanishStartTime) / Mathf.Max(_data.vanishTime, 0.01f);
            _body.SetVanish(1f - progress);

            if (progress >= 1f)
                Object.Destroy(_owner);
        }
    }
}
