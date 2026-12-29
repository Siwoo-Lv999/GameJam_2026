using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    /// <summary>체력이 일정 이하로 떨어지면 작은 나팔벌레들로 나뉜다. 작은 나팔벌레도 이 모듈로 다시 나뉜다.</summary>
    public class SplitModule : MonoModule
    {
        [Tooltip("비워두면 더 나뉘지 않는 마지막 몸이다")]
        [SerializeField] private Boss smallPrefab;
        [SerializeField, Min(1)] private int count = 2;
        [Tooltip("이 체력 비율 이하가 되면 분열한다")]
        [SerializeField, Range(0f, 0.9f)] private float healthRatio = 0.5f;
        [SerializeField] private float gap = 1.5f;

        /// <summary>이 몸과, 여기서 나올 작은 몸들을 모두 잡는 데 드는 체력. 난이도에 따른 배율은 뺀 값이다</summary>
        public float TotalHealth => OwnHealth + SmallHealth;

        /// <summary>TotalHealth에서 아직 남은 양</summary>
        public float RemainHealth
        {
            get
            {
                float ratio = (float)_health.Health / _health.MaxHealth;
                return OwnHealth * Mathf.InverseLerp(SplitRatio, 1f, ratio) + SmallHealth;
            }
        }

        /// <summary>갈라지기 시작했는지</summary>
        public bool IsSplit => _isSplit;

        private bool CanSplit => smallPrefab != null;
        private float SplitRatio => CanSplit ? healthRatio : 0f;
        private float OwnHealth => _baseHealth * (1f - SplitRatio);
        private float SmallHealth => CanSplit ? count * GetTotalHealth(smallPrefab) : 0f;

        private Boss _boss;
        private TrumpetHealthModule _health;
        private TrumpetHealthUI _healthUI;
        private int _baseHealth;
        private bool _isSplit;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _boss = owner as Boss;
            _health = owner.GetComponent<TrumpetHealthModule>();
            _health.OnDamage += HandleDamage;
            _health.MinHealth = CanSplit ? 1 : 0;
            _baseHealth = _health.MaxHealth;

            // 작은 나팔벌레는 체력바가 없고, 나뉠 때 원래 몸의 것을 이어받는다
            SetHealthUI(_boss.GetModule<TrumpetHealthUI>());
        }

        private void OnDestroy()
        {
            if (_health != null)
                _health.OnDamage -= HandleDamage;
            if (_healthUI != null)
                _healthUI.Remove(this);
        }

        /// <summary>체력을 새로 정하고 가득 채운다. 체력바도 그만큼 다시 찬다. health는 난이도에 따른 배율을 곱하기 전의 값이다</summary>
        public void RefillHealth(int health)
        {
            _baseHealth = health;
            _health.SetMaxHealth(Mathf.RoundToInt(health * _boss.Group.HealthScale));
            if (_healthUI != null)
                _healthUI.ShowDamage();
        }

        private static float GetTotalHealth(Boss prefab)
        {
            SplitModule split = prefab.GetComponent<SplitModule>();
            int health = prefab.GetComponent<HealthModule>().MaxHealth;
            return health * (1f - split.SplitRatio) + split.SmallHealth;
        }

        private void SetHealthUI(TrumpetHealthUI healthUI)
        {
            if (healthUI == null) return;

            _healthUI = healthUI;
            _healthUI.Add(this);
        }

        private void HandleDamage()
        {
            if (_healthUI != null)
                _healthUI.ShowDamage();

            if (!CanSplit || _isSplit || _health.Health > _health.MaxHealth * healthRatio) return;

            _isSplit = true;
            // 같은 타격에 무너지는 상태로 바뀌면 영영 갈라지지 못한다
            StaggerModule stagger = _boss.GetModule<StaggerModule>();
            if (stagger != null) stagger.IsBlocked = true;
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
                small.GetModule<SplitModule>().SetHealthUI(_healthUI);
            }

            if (_healthUI != null)
            {
                // 원래 몸이 없어져도 체력바는 남는다
                _healthUI.transform.SetParent(transform.parent);
                _healthUI.Remove(this);
            }

            _boss.Retire();
        }
    }
}
