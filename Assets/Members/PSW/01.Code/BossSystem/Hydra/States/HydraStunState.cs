using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    /// <summary>촉수를 늘어뜨리고 주저앉아 한동안 움직이지 못하다가 다시 일어난다.</summary>
    public class HydraStunState : HydraState
    {
        private readonly HydraStunStateSO _data;
        private readonly BossBurstModule _burst;

        private float _endTime;

        public HydraStunState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as HydraStunStateSO;
            Debug.Assert(_data != null, "Stun 상태에는 HydraStunStateSO를 넣어야 한다.");

            _burst = _boss.GetModule<BossBurstModule>();
        }

        public override void Enter()
        {
            _endTime = Time.time + _data.stunTime;
            _burst.BurstAt(_body.CrownPosition, _data.burstRadius);
            _body.SetStunned(true);
            BossSfx.Play(BossSound.StStagger);
        }

        protected override void OnUpdate()
        {
            if (Time.time >= _endTime)
                _boss.ChangeState(BossStateType.Idle);
        }

        public override void Exit()
        {
            _body.SetStunned(false);
            base.Exit();
            _stagger.Recover();
        }
    }
}
