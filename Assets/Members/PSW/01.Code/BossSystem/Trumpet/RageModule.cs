using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    /// <summary>
    /// 갈라져 나온 나팔벌레가 혼자 남으면 분노해서 빨라진다. 갈라지기 전의 몸은 처음부터 혼자라서 이 모듈을 붙이지 않는다.
    /// </summary>
    public class RageModule : MonoModule
    {
        [Tooltip("분노했을 때 헤엄, 조준, 쉬는 시간, 공격 준비가 빨라지는 배율")]
        [SerializeField, Min(1f)] private float rageSpeed = 1.4f;
        [Tooltip("분노할 때 체력을 이 값으로 바꾸고 가득 채운다. 0이면 그대로 둔다")]
        [SerializeField, Min(0)] private int rageHealth;
        [SerializeField] private Color rageColor = new(1f, 0.5f, 0.45f);
        [Tooltip("분노하는 순간 입에서 튀는 정도. 가장 큰 몸 기준")]
        [SerializeField] private float burstRadius = 1.6f;

        /// <summary>움직임에 곱하고, 기다리는 시간은 나눈다. 평소에는 1</summary>
        public float Speed => IsRaging ? rageSpeed : 1f;
        public bool IsRaging { get; private set; }

        private Boss _boss;
        private HealthModule _health;
        private SplitModule _split;
        private TrumpetBodyModule _body;
        private WarningModule _warning;
        private BossBurstModule _burst;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _boss = owner as Boss;
            _health = owner.GetComponent<HealthModule>();
            _split = owner.GetModule<SplitModule>();
            _body = owner.GetModule<TrumpetBodyModule>();
            _warning = owner.GetModule<WarningModule>();
            _burst = owner.GetModule<BossBurstModule>();
        }

        private void Update()
        {
            // 곧 갈라지면 다시 여럿이 되므로 분노하지 않는다
            if (IsRaging || !_boss.Group.IsLastOne || _health.IsDead || _split.IsSplit) return;

            IsRaging = true;
            if (rageHealth > 0) _split.RefillHealth(rageHealth);
            _warning.SetOriginColor(rageColor);
            _burst.BurstAt(_body.MouthPosition, burstRadius * _body.Size);
            BossSfx.Play(BossSound.StRoar);
        }
    }
}
