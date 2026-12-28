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

        protected float InputX => _player.Input.MoveInput.x;
        protected bool HasMoveInput => Mathf.Abs(InputX) > 0.01f;

        protected AbstractPlayerState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _player = owner.GetComponent<PlayerController>();
            _mover = _player.GetModule<PlayerMover>();
            _ground = _player.GetModule<GroundChecker>();
            _flip = _player.GetModule<PlayerFlip>();
        }

        protected override void OnUpdate() => _mover.SetXMove(InputX);
    }
}
