using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan.States
{
    /// <summary>힘이 빠져 떨다가 작아지며 사라진다. 남은 아메바들도 함께 녹는다.</summary>
    public class TupanDeadState : TupanState
    {
        private const float ShakeAmount = 0.07f;

        private readonly BossDeadStateSO _data;
        private readonly InfectModule _infect;
        private readonly ReverseModule _reverse;

        private float _vanishStartTime;

        public TupanDeadState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossDeadStateSO;
            Debug.Assert(_data != null, "Dead 상태에는 BossDeadStateSO를 넣어야 한다.");

            _infect = _boss.GetModule<InfectModule>();
            _reverse = _boss.GetModule<ReverseModule>();
        }

        public override void Enter()
        {
            _body.SetHittable(false);
            _body.SetShake(ShakeAmount);
            _body.Tail.GoLimp();
            _infect.MeltAll();
            _reverse.Clear();
            _vanishStartTime = Time.time + _data.stopTime;
        }

        protected override void OnUpdate()
        {
            float progress = (Time.time - _vanishStartTime) / Mathf.Max(_data.vanishTime, 0.01f);
            _body.SetScale(1f - progress);

            if (progress >= 1f)
                Object.Destroy(_owner);
        }
    }
}
