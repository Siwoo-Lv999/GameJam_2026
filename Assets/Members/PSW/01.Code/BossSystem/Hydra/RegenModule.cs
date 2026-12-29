using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    /// <summary>Each living mushroom contributes to regeneration.</summary>
    public class RegenModule : MonoModule
    {
        [Tooltip("HP restored per second by each living mushroom.")]
        [SerializeField, Min(0)] private int healPerMushroomPerSecond = 5;

        [Header("Color")]
        [Tooltip("재생하는 동안의 색")]
        [SerializeField] private Color regenTint = new(0.7f, 1f, 0.75f);
        [Tooltip("재생이 풀려 공격할 수 있을 때의 색")]
        [SerializeField] private Color weakTint = Color.white;

        private HealthModule _health;
        private MushroomModule _mushroom;
        private HydraBodyModule _body;
        private StaggerModule _stagger;

        // 체력이 정수라서 1이 모일 때까지 쌓아 둔다
        private float _stored;
        private bool _isSoundOn;
        private float _soundEndTime;

        // 체력이 가득 찬 채로 맞을 때마다 소리가 끊겼다 이어지지 않게 한다
        private const float SoundTail = 1f;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _health = owner.GetComponent<HealthModule>();
            _mushroom = owner.GetModule<MushroomModule>();
            _body = owner.GetModule<HydraBodyModule>();
            _stagger = owner.GetModule<StaggerModule>();
        }

        private void Update()
        {
            if (_health.IsDead)
            {
                SetSound(false);
                return;
            }

            int rate = _mushroom.AliveCount * healPerMushroomPerSecond;
            bool canRegen = rate > 0;
            _body.SetTint(canRegen ? regenTint : weakTint);
            // 재생하는 동안에는 때린 만큼 다시 차서 무너뜨려도 소용이 없다
            _stagger.IsBlocked = canRegen;

            bool isHealing = canRegen && _health.Health < _health.MaxHealth;
            if (isHealing) _soundEndTime = Time.time + SoundTail;
            SetSound(canRegen && Time.time < _soundEndTime);

            if (!isHealing)
            {
                _stored = 0f;
                return;
            }

            _stored += rate * Time.deltaTime;
            int amount = (int)_stored;
            if (amount <= 0) return;

            _stored -= amount;
            _health.Heal(amount);
        }

        private void OnDisable() => SetSound(false);

        private void SetSound(bool isOn)
        {
            if (_isSoundOn == isOn) return;

            _isSoundOn = isOn;
            if (isOn) BossSfx.Play(BossSound.HyRegen);
            else BossSfx.Stop(BossSound.HyRegen, 0.3f);
        }
    }
}
