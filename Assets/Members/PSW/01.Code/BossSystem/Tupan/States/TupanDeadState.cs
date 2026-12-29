using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan.States
{
    /// <summary>힘이 빠져 떨다가 터진다. 남은 아메바들은 녹는다.</summary>
    public class TupanDeadState : TupanState
    {
        private const float ShakeAmount = 0.07f;

        private readonly BossDeadStateSO _data;
        private readonly BossBurstModule _burst;
        private readonly MinionModule _minion;
        private readonly ReverseModule _reverse;

        private float _burstTime;

        public TupanDeadState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossDeadStateSO;
            Debug.Assert(_data != null, "Dead 상태에는 BossDeadStateSO를 넣어야 한다.");

            _burst = _boss.GetModule<BossBurstModule>();
            _minion = _boss.GetModule<MinionModule>();
            _reverse = _boss.GetModule<ReverseModule>();
        }

        public override void Enter()
        {
            BossSfx.Play(BossSound.ViDeath);
            _body.SetHittable(false);
            _body.ShowDead();
            _body.SetShake(ShakeAmount);
            _body.Tail.GoLimp();
            _minion.MeltAll();
            _reverse.Clear();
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
