using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.States
{
    public class PlayerIdleState : AbstractPlayerState
    {
        public PlayerIdleState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        protected override void OnUpdate()
        {
            base.OnUpdate();

            if (!_ground.IsGround)
                _player.ChangeState(PlayerState.Air);
            else if (HasMoveInput)
                _player.ChangeState(PlayerState.Move);
        }
    }
}
