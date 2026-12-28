using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.PlayerSystem.Modules;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.States
{
    /// <summary>
    /// 유리병 안에서 쉬는 동안 몸을 숨기고 멈춘다. 자는 모습은 휴식 지점이 보여 준다.
    /// 물리에서도 빠지므로 적에게 맞거나 밀리지 않는다.
    /// </summary>
    public class PlayerRestState : AbstractPlayerState
    {
        private readonly PlayerAnimator _visual;
        private readonly PlayerDash _dash;
        private readonly PlayerAttack _attack;
        private readonly GrappleHookModule _hook;

        public PlayerRestState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _visual = _player.GetModule<PlayerAnimator>();
            _dash = _player.GetModule<PlayerDash>();
            _attack = _player.GetModule<PlayerAttack>();
            _hook = _player.GetModule<GrappleHookModule>();
        }

        public override void Enter()
        {
            base.Enter();
            _hook.Cancel();
            _attack.Cancel();
            SetControl(false);
        }

        public override void Exit()
        {
            base.Exit();
            SetControl(true);
        }

        protected override void OnUpdate() { }

        private void SetControl(bool value)
        {
            _player.Rb.linearVelocity = Vector2.zero;
            _player.Rb.simulated = value;
            _mover.enabled = value;
            _dash.enabled = value;
            _attack.enabled = value;
            _hook.enabled = value;
            _visual.SetVisible(value);
        }
    }
}
