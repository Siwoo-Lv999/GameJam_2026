using System;
using _LumenLib.FsmSystem.Runtime;
using _LumenLib.ModuleSystem;
using Members.KJS._01.Scripts.Modules;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [DefaultExecutionOrder(-100)]
    public class Enemy : ModuleOwner
    {
        [SerializeField] private EnemyInfoSo enemyInfoSo;
        [SerializeField] private StateListSO stateList;

        private StateMachine _stateMachine;

        internal CellMotion Motion { get; private set; }
        public EnemyInfoSo Info => enemyInfoSo;
        public EnemyStateType CurrentState { get; private set; }
        public bool IsDead => CurrentState == EnemyStateType.Dead;
        public event Action<Enemy> OnEnemyDead;

        protected override void Awake()
        {
            if (enemyInfoSo == null || stateList == null)
            {
                Debug.LogError($"[{name}] EnemyInfoSo와 StateListSO를 연결하세요.", this);
                enabled = false;
                return;
            }

            base.Awake();
            Motion = gameObject.AddComponent<EnemyFeedbackModule>().Bind(this);
            _stateMachine = new StateMachine(gameObject, stateList.states);
        }

        private void Start() => ChangeState(EnemyStateType.Idle);

        private void Update() => _stateMachine.UpdateMachine();

        public void ChangeState(EnemyStateType next)
        {
            if (IsDead) return;

            CurrentState = next;
            _stateMachine.ChangeState((int)next);

            if (next == EnemyStateType.Dead)
                OnEnemyDead?.Invoke(this);
        }

        // 플레이어의 패링 쪽에서 호출한다. 패링할 수 있는 공격 중일 때만 성공한다.
        public bool TryParry()
        {
            if (_stateMachine == null || IsDead) return false;

            EnemyAttackModule attack = GetModule<EnemyAttackModule>();
            if (attack == null || !attack.CanBeParried) return false;

            ChangeState(EnemyStateType.Stun);
            return true;
        }
    }
}
