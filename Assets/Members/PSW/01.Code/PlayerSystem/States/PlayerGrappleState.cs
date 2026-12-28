using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.PlayerSystem.Modules;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.States
{
    /// <summary>갈고리가 몸을 끄는 동안 무버를 멈춘다. 갈고리가 끝나면 PlayerController가 Air로 바꾼다.</summary>
    public class PlayerGrappleState : AbstractPlayerState
    {
        private readonly GrappleHookModule _hook;

        public PlayerGrappleState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _hook = _player.GetModule<GrappleHookModule>();
        }

        public override void Enter()
        {
            base.Enter();
            _mover.enabled = false;
        }

        public override void Exit()
        {
            base.Exit();
            _hook.Cancel();
            _mover.enabled = true;
        }
    }
}
