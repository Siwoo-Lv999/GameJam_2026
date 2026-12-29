using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.PlayerSystem.Modules;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem.States
{
    /// <summary>조작을 막고 쓰러진 뒤 씬을 다시 연다. 공중에서 죽어도 떨어지도록 무버는 켜 둔다.</summary>
    public class PlayerDeadState : AbstractPlayerState
    {
        // 쓰러진 모습을 보여 준 뒤 화면이 어두워지기 시작한다
        private const float RespawnDelay = 1.3f;

        private readonly PlayerDeathEffect _effect;
        private readonly PlayerDash _dash;
        private readonly PlayerAttack _attack;
        private readonly GrappleHookModule _hook;

        private float _respawnTime;
        private bool _isRespawning;

        public PlayerDeadState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _effect = _player.GetModule<PlayerDeathEffect>();
            _dash = _player.GetModule<PlayerDash>();
            _attack = _player.GetModule<PlayerAttack>();
            _hook = _player.GetModule<GrappleHookModule>();
        }

        public override void Enter()
        {
            base.Enter();
            _player.Input.SetDisable();
            _mover.SetXMove(0f);
            _mover.ConsumeJumpBuffer();
            _hook.Cancel();
            _attack.Cancel();
            _hook.enabled = false;
            _attack.enabled = false;
            _dash.enabled = false;

            _effect.Play();
            _respawnTime = Time.time + RespawnDelay;
        }

        protected override void OnUpdate()
        {
            if (_isRespawning || Time.time < _respawnTime) return;

            _isRespawning = true;
            PlayerRespawn.Begin(_player.Rb.position);
        }
    }
}
