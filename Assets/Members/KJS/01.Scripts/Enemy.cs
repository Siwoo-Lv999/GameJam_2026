using System;
using _LumenLib.FsmSystem.Runtime;
using _LumenLib.ModuleSystem;
using Members.KJS._01.Scripts.Modules;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    public class Enemy : ModuleOwner
    {
        [SerializeField] private EnemyInfoSo enemyInfoSo;
        [SerializeField] private StateListSO stateList;

        private StateMachine _stateMachine;

        public EnemyInfoSo Info => enemyInfoSo;
        public EnemyStateType CurrentState { get; private set; }
        public bool IsDead => CurrentState == EnemyStateType.Dead;

        // 연쇄 돌진 등 외부 시스템이 처치 순간을 알 수 있도록 알린다.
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

        // 플레이어의 패링 쪽에서 호출한다. 공격 준비 동작 중일 때만 성공한다.
        public bool TryParry()
        {
            if (_stateMachine == null || IsDead || !GetModule<EnemyAttackModule>().IsWindingUp) return false;

            ChangeState(EnemyStateType.Stun);
            return true;
        }
    }
}
