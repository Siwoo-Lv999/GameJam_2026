using System;
using _LumenLib.FsmSystem.Runtime;
using _LumenLib.ModuleSystem;
using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    public class Boss : ModuleOwner
    {
        // 브금이 바뀔 때와 보스를 잡았을 때 앞 브금이 줄어드는 시간
        private const float BgmChangeTime = 0.8f;
        private const float BgmEndTime = 2.5f;

        [SerializeField] private StateListSO stateList;
        [SerializeField] private BossStateType startState = BossStateType.Idle;
        [Tooltip("비워두면 시작할 때 Player 태그로 찾는다")]
        [SerializeField] private Transform target;
        [Tooltip("피해를 받을 때 나는 소리")]
        [SerializeField] private BossSound hitSound = BossSound.CommonBossHit;

        [Tooltip("나타날 때부터 전투가 끝날 때까지 흐르는 브금. 비워두면 흐르던 브금을 그대로 둔다")]
        [SerializeField] private SoundClipSO bgm;

        /// <summary>싸울 상대. 등장 연출이 끝나기 전에는 없는 것으로 쳐서 공격하지 않는다</summary>
        public Transform Target => _isWaiting ? null : target;

        /// <summary>같은 전투에 속한 보스들. 분열하면 새 보스들이 이어받는다</summary>
        public BossGroup Group { get; private set; } = new();

        /// <summary>전투의 마지막 보스가 죽으면 그 몸의 위치를 넘긴다. 분열한 보스는 전부 죽어야 불린다.</summary>
        public static event Action<Vector2> OnAnyDefeated;

        /// <summary>지금 상태로 바뀌기 직전의 상태</summary>
        public BossStateType PreviousState { get; private set; }

        private StateMachine _stateMachine;
        private HealthModule _health;
        private BossStateType _state;
        private bool _isWaiting;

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
            _health.OnDamage += PlayHitSound;

            PlayBgm();
        }

        private void OnDestroy()
        {
            if (_health == null) return;

            _health.OnDead -= Die;
            _health.OnDamage -= PlayHitSound;
        }

        internal void SetBattleMusic(SoundClipSO track) => bgm = track;

        private void PlayBgm()
        {
            if (bgm == null || !ServiceLocator.TryGet(out SoundManager sound) || sound.CurrentBgm == bgm) return;

            sound.FadeOutBGM(BgmChangeTime);
            sound.Play(bgm);
        }

        private void PlayHitSound() => BossSfx.Play(hitSound);

        private void Update() => _stateMachine.UpdateMachine();

        public void ChangeState(BossStateType state)
        {
            PreviousState = _state;
            _state = state;
            _stateMachine.ChangeState((int)state);
        }

        /// <summary>StartFight를 부를 때까지 공격하지 않고 기다린다. 막 만들었을 때 부른다.</summary>
        public void Wait() => _isWaiting = true;

        public void StartFight()
        {
            _isWaiting = false;
            // 기다리는 동안 쉬는 시간이 다 지나서, 처음부터 다시 쉬지 않으면 바로 공격한다
            if (_state == BossStateType.Idle) ChangeState(BossStateType.Idle);
        }

        private void Die()
        {
            // 죽는 상태가 콜라이더를 끄기 전에 몸의 자리를 구한다
            Vector2 position = GetBodyPosition();
            GetModule<BossBurstModule>().StartPopping();
            ChangeState(BossStateType.Dead);
            Group.Remove();

            if (!Group.IsDefeated) return;

            if (ServiceLocator.TryGet(out SoundManager sound)) sound.FadeOutBGM(BgmEndTime);
            OnAnyDefeated?.Invoke(position);
        }

        // 루트가 발밑이거나 움직이지 않는 보스도 있어서 콜라이더로 구한다
        private Vector2 GetBodyPosition()
        {
            Collider2D body = GetComponentInChildren<Collider2D>();
            return body != null && body.enabled ? body.ClosestPoint(body.bounds.center) : transform.position;
        }

        public void JoinGroup(BossGroup group)
        {
            Group = group;
            Group.Add();
            ApplyHealthScale(group.HealthScale);
        }

        /// <summary>체력에 scale을 곱한다. 막 만들었을 때 한 번만 부른다.</summary>
        public void ScaleHealth(float scale)
        {
            Group.HealthScale = scale;
            ApplyHealthScale(scale);
        }

        // 아메바는 맞는 부위의 체력이 보스보다 작으면 안 되므로 자식까지 함께 늘린다
        private void ApplyHealthScale(float scale)
        {
            foreach (HealthModule health in GetComponentsInChildren<HealthModule>(true))
                health.SetMaxHealth(Mathf.RoundToInt(health.MaxHealth * scale));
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
