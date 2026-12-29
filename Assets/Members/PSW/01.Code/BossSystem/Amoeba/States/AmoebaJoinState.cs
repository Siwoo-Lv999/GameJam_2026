using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba.States
{
    /// <summary>흩어진 아메바들이 다시 모여 군체가 된다.</summary>
    public class AmoebaJoinState : AmoebaState
    {
        private readonly AmoebaJoinStateSO _data;

        private float _endTime;
        private bool _isJoined;

        public AmoebaJoinState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as AmoebaJoinStateSO;
            Debug.Assert(_data != null, "Join 상태에는 AmoebaJoinStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _isJoined = false;
            _colony.Join(_data.joinTime);
        }

        protected override void OnUpdate()
        {
            if (!_isJoined)
            {
                if (!_colony.HasArrived) return;

                _isJoined = true;
                _endTime = Time.time + _data.recoverTime;
                _colony.Tighten();
                BossSfx.Play(BossSound.CoMerge);
                _colony.Squash(_data.squash);
            }
            else if (Time.time >= _endTime)
                _boss.ChangeState(BossStateType.Idle);
        }
    }
}
