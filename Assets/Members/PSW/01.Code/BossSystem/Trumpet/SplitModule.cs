using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    /// <summary>체력이 일정 이하로 떨어지면 작은 나팔벌레들로 나뉜다.</summary>
    public class SplitModule : MonoModule
    {
        [SerializeField] private Boss smallPrefab;
        [SerializeField, Min(1)] private int count = 2;
        [Tooltip("이 체력 비율 이하가 되면 분열한다")]
        [SerializeField, Range(0f, 1f)] private float healthRatio = 0.5f;
        [SerializeField] private float gap = 1.5f;

        private Boss _boss;
        private HealthModule _health;
        private bool _isSplit;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _boss = owner as Boss;
            _health = owner.GetComponent<HealthModule>();
            _health.OnDamage += HandleDamage;
        }

        private void OnDestroy()
        {
            if (_health != null)
                _health.OnDamage -= HandleDamage;
        }

        private void HandleDamage()
        {
            if (_isSplit || _health.Health <= 0 || _health.Health > _health.MaxHealth * healthRatio) return;

            _isSplit = true;
            _boss.ChangeState(BossStateType.Split);
        }

        /// <summary>작은 나팔벌레들을 만들고 원래 몸은 없앤다.</summary>
        public void Split()
        {
            TrumpetBodyModule body = _boss.GetModule<TrumpetBodyModule>();

            for (int i = 0; i < count; i++)
            {
                Vector3 offset = transform.right * ((i - (count - 1) * 0.5f) * gap);
                Boss small = Instantiate(smallPrefab, transform.position + offset, transform.rotation, transform.parent);
                small.JoinGroup(_boss.Group);
                small.SetTarget(_boss.Target);
                small.GetModule<TrumpetBodyModule>().MoveArea = body.MoveArea;
            }

            _boss.Retire();
        }
    }
}
