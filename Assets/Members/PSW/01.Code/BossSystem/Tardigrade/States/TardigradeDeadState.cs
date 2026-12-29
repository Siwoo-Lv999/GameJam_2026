using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade.States
{
    /// <summary>뒤집힌 채 떨다가 다리가 축 늘어지고 작아지며 사라진다.</summary>
    public class TardigradeDeadState : TardigradeState
    {
        private const float ShakeAmount = 0.07f;
        private const float RollTime = 0.3f;

        private readonly BossDeadStateSO _data;

        private float _vanishStartTime;

        public TardigradeDeadState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossDeadStateSO;
            Debug.Assert(_data != null, "Dead 상태에는 BossDeadStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _body.SetHittable(false);
            _body.SetRoll(180f, RollTime);
            _body.SetShake(ShakeAmount);
            _body.GoLimp();
            _vanishStartTime = Time.time + _data.stopTime;
        }

        protected override void OnUpdate()
        {
            if (Time.time < _vanishStartTime) return;

            float progress = (Time.time - _vanishStartTime) / Mathf.Max(_data.vanishTime, 0.01f);
            _body.SetShake(0f);
            _body.SetScale(Mathf.Clamp01(1f - progress));

            if (progress >= 1f)
                Object.Destroy(_owner);
        }
    }
}
