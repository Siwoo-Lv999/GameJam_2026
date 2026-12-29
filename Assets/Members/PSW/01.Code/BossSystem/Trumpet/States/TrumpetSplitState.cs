using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet.States
{
    /// <summary>몸을 떨며 움츠렸다가 작은 나팔벌레들로 나뉜다.</summary>
    public class TrumpetSplitState : TrumpetState
    {
        private readonly TrumpetSplitStateSO _data;
        private readonly SplitModule _split;

        private float _endTime;

        public TrumpetSplitState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TrumpetSplitStateSO;
            Debug.Assert(_data != null, "Split 상태에는 TrumpetSplitStateSO를 넣어야 한다.");

            _split = _boss.GetModule<SplitModule>();
        }

        public override void Enter()
        {
            _endTime = Time.time + _data.splitTime;
            // 갈라지기 전에 맞아 죽지 않게 한다
            SetInvincible(true);
            _body.StopSwim();
            _body.Play(TrumpetClip.Stun);
            _body.AimUp();
            _body.SwayMultiplier = 0f;
            _warning.Play(_data.warningColor);
            BossSfx.Play(BossSound.StSplitReady);
        }

        // 갈라지기 전에 죽으면 준비하던 소리도 멈춘다
        public override void Exit()
        {
            base.Exit();
            BossSfx.Stop(BossSound.StSplitReady);
        }

        protected override void OnUpdate()
        {
            float shake = Mathf.Sin(Time.time * 40f) * _data.shakeAmount;
            _body.SetStretch(0.85f + shake, 8f);

            if (Time.time >= _endTime)
            {
                BossSfx.Stop(BossSound.StSplitReady, 0.05f);
                BossSfx.Play(BossSound.StSplit);
                _split.Split();
            }
        }
    }
}
