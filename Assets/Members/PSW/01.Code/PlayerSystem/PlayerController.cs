using _LumenLib.FsmSystem.Runtime;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.PlayerSystem.Modules;
using Members.PSW._01.Code.PlayerSystem.States;
using UnityEngine;

namespace Members.PSW._01.Code.PlayerSystem
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : ModuleOwner
    {
        [field: SerializeField] public Rigidbody2D Rb { get; private set; }
        [field: SerializeField] public PlayerInputSO Input { get; private set; }

        [SerializeField] private StateListSO stateList;

        public PlayerState CurrentState { get; private set; }

        private StateMachine _stateMachine;
        private GrappleHookModule _hook;
        private PlayerDash _dash;

        protected override void Awake()
        {
            base.Awake();

            _hook = GetModule<GrappleHookModule>();
            _hook.OnControlStarted += HandleGrappleStarted;
            _hook.OnControlEnded += HandleGrappleEnded;

            _dash = GetModule<PlayerDash>();
            _dash.OnDashStarted += HandleDashStarted;
            _dash.OnDashEnded += HandleDashEnded;

            _stateMachine = new StateMachine(gameObject, stateList.states);
            ChangeState(PlayerState.Idle);
        }

        private void OnEnable() => Input.SetEnable();

        private void OnDisable() => Input.SetDisable();

        private void OnDestroy()
        {
            if (_hook != null)
            {
                _hook.OnControlStarted -= HandleGrappleStarted;
                _hook.OnControlEnded -= HandleGrappleEnded;
            }

            if (_dash != null)
            {
                _dash.OnDashStarted -= HandleDashStarted;
                _dash.OnDashEnded -= HandleDashEnded;
            }
        }

        private void Update() => _stateMachine.UpdateMachine();

        public void ChangeState(PlayerState newState)
        {
            CurrentState = newState;
            _stateMachine.ChangeState((int)newState);
        }

        private void HandleGrappleStarted() => ChangeState(PlayerState.Grapple);

        private void HandleGrappleEnded() => ChangeState(PlayerState.Air);

        private void HandleDashStarted() => ChangeState(PlayerState.Dash);

        private void HandleDashEnded() => ChangeState(PlayerState.Air);
    }
}
