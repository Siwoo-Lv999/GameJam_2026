using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.PlayerSystem.Modules;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.States
{
    public abstract class AbstractPlayerState : AbstractState
    {
        protected readonly PlayerController _player;
        protected readonly PlayerMover _mover;
        protected readonly GroundChecker _ground;
        protected readonly PlayerFlip _flip;
        protected readonly PlayerAnimator _animator;

        protected float InputX => _mover.IsMoveReversed ? -_player.Input.MoveInput.x : _player.Input.MoveInput.x;
        protected bool HasMoveInput => Mathf.Abs(InputX) > 0.01f;

        protected AbstractPlayerState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _player = owner.GetComponent<PlayerController>();
            _mover = _player.GetModule<PlayerMover>();
            _ground = _player.GetModule<GroundChecker>();
            _flip = _player.GetModule<PlayerFlip>();
            _animator = _player.GetModule<PlayerAnimator>();

            // 애니메이터 기본값이 켜져 있을 수 있어서 끄고 시작한다
            SetAnimation(false);
        }

        /// <summary>StateSO의 animHash 파라미터를 상태에 있는 동안 켠다.</summary>
        public override void Enter() => SetAnimation(true);

        public override void Exit() => SetAnimation(false);

        protected void SetAnimation(bool value) => _animator.SetBool(_stateSO.animHash, value);

        protected override void OnUpdate() => _mover.SetXMove(InputX);
    }
}
