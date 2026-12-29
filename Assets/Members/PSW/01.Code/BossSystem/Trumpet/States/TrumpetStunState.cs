using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet.States
{
    /// <summary>삼킨 것을 토하며 주저앉아 한동안 움직이지 못하고, 몸을 떨며 다시 일어난다.</summary>
    public class TrumpetStunState : TrumpetState
    {
        private readonly TrumpetStunStateSO _data;
        private readonly BossBurstModule _burst;

        private float _endTime;

        public TrumpetStunState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TrumpetStunStateSO;
            Debug.Assert(_data != null, "Stun 상태에는 TrumpetStunStateSO를 넣어야 한다.");

            _burst = _boss.GetModule<BossBurstModule>();
        }

        public override void Enter()
        {
            _endTime = Time.time + _data.stunTime;
            _burst.BurstAt(_body.MouthPosition, _data.burstRadius * _body.Size);
            _body.Play(TrumpetClip.Stun);
            _body.SetStretch(_data.stretch, 6f);
            _body.TurnMultiplier = 0f;
            _body.SwayMultiplier = 0f;
            BossSfx.Play(BossSound.StStagger);
        }

        protected override void OnUpdate()
        {
            float remain = _endTime - Time.time;
            if (remain <= 0f)
            {
                _boss.ChangeState(BossStateType.Idle);
                return;
            }

            if (remain > _data.wakeTime) return;

            float rise = Mathf.Lerp(1f, _data.stretch, remain / _data.wakeTime);
            _body.SetStretch(rise + Mathf.Sin(Time.time * 40f) * _data.shakeAmount, 8f);
        }

        public override void Exit()
        {
            base.Exit();
            _stagger.Recover();
        }
    }
}
