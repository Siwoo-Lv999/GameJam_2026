using _LumenLib.FsmSystem.Runtime;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    public class Boss : ModuleOwner
    {
        [SerializeField] private StateListSO stateList;
        [SerializeField] private BossStateType startState = BossStateType.Idle;
        [Tooltip("비워두면 시작할 때 Player 태그로 찾는다")]
        [SerializeField] private Transform target;

        public Transform Target => target;

        private StateMachine _stateMachine;
        private HealthModule _health;

        private void Start()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                    target = player.transform;
            }

            _stateMachine = new StateMachine(gameObject, stateList.states);
            ChangeState(startState);

            _health = GetComponent<HealthModule>();
            _health.OnDead += Die;
        }

        private void OnDestroy()
        {
            if (_health != null)
                _health.OnDead -= Die;
        }

        private void Update() => _stateMachine.UpdateMachine();

        public void ChangeState(BossStateType state) => _stateMachine.ChangeState((int)state);

        private void Die() => ChangeState(BossStateType.Dead);

        public void SetTarget(Transform newTarget) => target = newTarget;
    }
}
