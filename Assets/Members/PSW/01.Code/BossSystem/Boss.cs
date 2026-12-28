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

        /// <summary>같은 전투에 속한 보스들. 분열하면 새 보스들이 이어받는다</summary>
        public BossGroup Group { get; private set; } = new();

        private StateMachine _stateMachine;
        private HealthModule _health;

        protected override void Awake()
        {
            Group.Add();
            base.Awake();
        }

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

        private void Die()
        {
            ChangeState(BossStateType.Dead);
            Group.Remove();
        }

        public void JoinGroup(BossGroup group)
        {
            Group = group;
            Group.Add();
        }

        /// <summary>죽지 않고 전투에서 빠진다. 분열한 뒤 원래 몸을 없앨 때 쓴다.</summary>
        public void Retire()
        {
            Group.Remove();
            Destroy(gameObject);
        }

        public void SetTarget(Transform newTarget) => target = newTarget;
    }
}
