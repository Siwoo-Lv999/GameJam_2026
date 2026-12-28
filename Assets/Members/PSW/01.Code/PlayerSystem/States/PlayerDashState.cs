using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.PlayerSystem.Modules;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.States
{
    /// <summary>대시하는 동안 무버를 멈춘다. 대시가 끝나면 PlayerController가 Air로 바꾼다.</summary>
    public class PlayerDashState : AbstractPlayerState
    {
        private readonly PlayerDash _dash;
        private readonly GrappleHookModule _hook;

        public PlayerDashState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _dash = _player.GetModule<PlayerDash>();
            _hook = _player.GetModule<GrappleHookModule>();
        }

        public override void Enter()
        {
            base.Enter();
            _hook.Cancel();
            _mover.enabled = false;
        }

        // 대시 중에 갈고리가 걸려도 여기서 끊긴다
        public override void Exit()
        {
            base.Exit();
            _dash.Cancel();
            _mover.enabled = true;
        }
    }
}
