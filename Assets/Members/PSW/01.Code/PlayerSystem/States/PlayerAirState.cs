using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.States
{
    public class PlayerAirState : AbstractPlayerState
    {
        public PlayerAirState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        protected override void OnUpdate()
        {
            base.OnUpdate();
            _flip.Flip(InputX);

            if (_ground.IsGround)
                _player.ChangeState(HasMoveInput ? PlayerState.Move : PlayerState.Idle);
        }
    }
}
