using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet.States
{
    /// <summary>그 자리에 멈춘 뒤 쪼그라들며 사라진다.</summary>
    public class TrumpetDeadState : TrumpetState
    {
        private readonly BossDeadStateSO _data;

        private float _vanishStartTime;

        public TrumpetDeadState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossDeadStateSO;
            Debug.Assert(_data != null, "Dead 상태에는 BossDeadStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _body.StopSwim();
            _body.Play(TrumpetClip.Dead);
            _body.TurnMultiplier = 0f;
            _body.SwayMultiplier = 0f;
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
