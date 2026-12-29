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
        private EnemyPoolObject _poolObject;
        private IRespawnable[] _respawnables;

        internal CellMotion Motion { get; private set; }
        public EnemyInfoSo Info => enemyInfoSo;
        public EnemyStateType CurrentState { get; private set; }
        public bool IsDead => CurrentState == EnemyStateType.Dead;
        public event Action<Enemy> OnEnemyDead;
        /// <summary>어떤 적이든 죽으면 불린다. 나뉘어 나온 조각도 포함한다.</summary>
        public static event Action<Enemy> OnAnyEnemyDead;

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
            _poolObject = GetComponent<EnemyPoolObject>();
            _respawnables = GetComponentsInChildren<IRespawnable>(true);
        }

        private void Start() => ChangeState(EnemyStateType.Idle);

        private void Update() => _stateMachine.UpdateMachine();

        public void ChangeState(EnemyStateType next)
        {
            if (IsDead) return;

            CurrentState = next;
            _stateMachine.ChangeState((int)next);

            if (next != EnemyStateType.Dead) return;
            OnEnemyDead?.Invoke(this);
            OnAnyEnemyDead?.Invoke(this);
        }

        // 풀에서 꺼낼 때마다 새로 태어난 것처럼 되돌린다.
        public void Respawn()
        {
            if (_stateMachine == null) return;

            CurrentState = EnemyStateType.Idle;
            foreach (IRespawnable module in _respawnables)
                module.Respawn();
            ChangeState(EnemyStateType.Idle);
        }

        // 하던 공격을 끝내서 표시나 붙잡은 플레이어가 남지 않게 한다.
        public void CancelAction()
        {
            if (_stateMachine != null) ChangeState(EnemyStateType.Idle);
        }

        public void Remove()
        {
            if (_poolObject != null && _poolObject.IsSpawned) _poolObject.ReturnToPool();
            else Destroy(gameObject);
        }

        // 플레이어의 패링 쪽에서 호출한다. 패링할 수 있는 공격 중일 때만 성공한다.
        public bool TryParry()
        {
            if (_stateMachine == null || IsDead) return false;

            EnemyAttackModule attack = GetModule<EnemyAttackModule>();
            if (attack == null || !attack.CanBeParried) return false;

            ChangeState(EnemyStateType.Stun);
            EnemySfx.Play(EnemySfx.Cue.Parry, transform.position);
            return true;
        }
    }
}
