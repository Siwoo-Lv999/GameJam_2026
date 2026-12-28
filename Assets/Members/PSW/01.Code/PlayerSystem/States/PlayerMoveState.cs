using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.States
{
    public class PlayerMoveState : AbstractPlayerState
    {
        // 방향을 바꿀 때 키가 잠깐 비거나 겹쳐도 대기 애니메이션이 끼어들지 않게 한다
        private const float StopDelay = 0.12f;

        private float _lastInputTime;

        public PlayerMoveState(GameObject owner, StateSO stateData) : base(owner, stateData) { }

        public override void Enter()
        {
            base.Enter();
            _lastInputTime = Time.time;
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();
            _flip.Flip(InputX);
            if (HasMoveInput) _lastInputTime = Time.time;

            if (!_ground.IsGround)
                _player.ChangeState(PlayerState.Air);
            else if (Time.time - _lastInputTime > StopDelay)
                _player.ChangeState(PlayerState.Idle);
        }
    }
}
