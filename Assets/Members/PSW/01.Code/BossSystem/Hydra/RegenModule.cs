using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    /// <summary>발광 버섯이 살아 있는 동안 체력을 빠르게 회복한다. 버섯이 전부 부서지면 재생이 풀린다.</summary>
    public class RegenModule : MonoModule
    {
        [Tooltip("초당 회복량. 플레이어가 때리는 것보다 빨라야 한다")]
        [SerializeField] private int healPerSecond = 60;

        [Header("Color")]
        [Tooltip("재생하는 동안의 색")]
        [SerializeField] private Color regenTint = new(0.7f, 1f, 0.75f);
        [Tooltip("재생이 풀려 공격할 수 있을 때의 색")]
        [SerializeField] private Color weakTint = Color.white;

        private HealthModule _health;
        private MushroomModule _mushroom;
        private HydraBodyModule _body;

        // 체력이 정수라서 1이 모일 때까지 쌓아 둔다
        private float _stored;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _health = owner.GetComponent<HealthModule>();
            _mushroom = owner.GetModule<MushroomModule>();
            _body = owner.GetModule<HydraBodyModule>();
        }

        private void Update()
        {
            if (_health.IsDead) return;

            bool canRegen = _mushroom.HasMushroom;
            _body.SetTint(canRegen ? regenTint : weakTint);

            if (!canRegen || _health.Health >= _health.MaxHealth)
            {
                _stored = 0f;
                return;
            }

            _stored += healPerSecond * Time.deltaTime;
            int amount = (int)_stored;
            if (amount <= 0) return;

            _stored -= amount;
            _health.Heal(amount);
        }
    }
}
