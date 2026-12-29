using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade.States
{
    /// <summary>뒤집힌 채 떨다가 다리가 축 늘어지고 터진다.</summary>
    public class TardigradeDeadState : TardigradeState
    {
        private const float ShakeAmount = 0.07f;

        private readonly BossDeadStateSO _data;
        private readonly BossBurstModule _burst;

        private float _burstTime;

        public TardigradeDeadState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossDeadStateSO;
            Debug.Assert(_data != null, "Dead 상태에는 BossDeadStateSO를 넣어야 한다.");

            _burst = _boss.GetModule<BossBurstModule>();
        }

        public override void Enter()
        {
            BossSfx.Play(BossSound.TdDeath);
            _body.SetHittable(false);
            _body.Play(TardigradeClip.Dead);
            _body.SetShake(ShakeAmount);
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
