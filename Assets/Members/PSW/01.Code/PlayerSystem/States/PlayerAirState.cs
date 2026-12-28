using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.States
{
    public class PlayerAirState : AbstractPlayerState
    {
        private float VelocityY => _player.Rb.linearVelocity.y;

        public PlayerAirState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        // 올라갈 때도 이 상태라서, 내려가는 동안에만 낙하 애니메이션을 켠다
        public override void Enter() => SetAnimation(VelocityY < 0f);

        protected override void OnUpdate()
        {
            base.OnUpdate();
            _flip.Flip(InputX);

            // 착지하는 순간 속도가 0이 되므로, 0일 때는 바꾸지 않아야 다른 애니메이션이 끼지 않는다
            if (Mathf.Abs(VelocityY) > 0.01f)
                SetAnimation(VelocityY < 0f);

            if (_ground.IsGround)
                _player.ChangeState(HasMoveInput ? PlayerState.Move : PlayerState.Idle);
        }
    }
}
