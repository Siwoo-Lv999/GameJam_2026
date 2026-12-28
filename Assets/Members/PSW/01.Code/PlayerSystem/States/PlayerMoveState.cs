using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.States
{
    public class PlayerMoveState : AbstractPlayerState
    {
        public PlayerMoveState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        protected override void OnUpdate()
        {
            base.OnUpdate();
            _flip.Flip(InputX);

            if (!_ground.IsGround)
                _player.ChangeState(PlayerState.Air);
            else if (!HasMoveInput)
                _player.ChangeState(PlayerState.Idle);
        }
    }
}
