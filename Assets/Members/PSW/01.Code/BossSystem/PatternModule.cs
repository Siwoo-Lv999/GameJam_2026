using System;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    [Serializable]
    public struct BossPattern
    {
        public BossStateType state;
        [Min(0f)] public float weight;
        public float minDistance;
        public float maxDistance;
        [Tooltip("체력이 이 비율 아래로 내려가야 쓴다. 풀리면 바로 다음 공격으로 한 번 쓴다. 0이면 처음부터 쓴다")]
        [Range(0f, 1f)] public float unlockHealth;

        public bool IsInRange(float distance) => distance >= minDistance && distance <= maxDistance;
    }

    /// <summary>다음에 쓸 공격을 가중치 랜덤으로 고른다. 직전 공격은 빼고 고른다.</summary>
    public class PatternModule : MonoModule
    {
        [field: SerializeField] public float AttackInterval { get; private set; } = 3f;
        [SerializeField] private BossPattern[] patterns;

        private int _lastIndex = -1;
        private SummonModule _summon;
        private HealthModule _health;
        private bool[] _isRevealed;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _summon = owner.GetModule<SummonModule>();
            _health = owner.GetComponent<HealthModule>();
            _isRevealed = new bool[patterns.Length];
        }

        /// <summary>거리를 넣으면 그 거리에서 쓸 수 있는 공격 중에서만 고른다.</summary>
        public BossPattern PickNext(float? distance = null)
        {
            int revealed = Array.FindIndex(patterns, pattern => pattern.unlockHealth > 0f && IsUnlocked(pattern));
            if (revealed >= 0 && !_isRevealed[revealed])
            {
                _isRevealed[revealed] = true;
                _lastIndex = revealed;
                return patterns[revealed];
            }

            float total = 0f;
            for (int i = 0; i < patterns.Length; i++)
                total += GetWeight(i, distance);

            float random = UnityEngine.Random.value * total;
            int picked = Mathf.Max(_lastIndex, 0);

            for (int i = 0; i < patterns.Length; i++)
            {
                float weight = GetWeight(i, distance);
                if (weight <= 0f) continue;

                picked = i;
                random -= weight;
                if (random <= 0f) break;
            }

            _lastIndex = picked;
            return patterns[picked];
        }

        /// <summary>고르지 않고 바로 이어서 쓴 공격도 직전 공격으로 친다.</summary>
        public void MarkUsed(BossStateType state)
        {
            int index = Array.FindIndex(patterns, pattern => pattern.state == state);
            if (index >= 0) _lastIndex = index;
        }

        private float GetWeight(int index, float? distance)
        {
            BossPattern pattern = patterns[index];
            bool isInRange = distance == null || pattern.IsInRange(distance.Value);
            return index == _lastIndex || !isInRange || !CanUse(pattern) ? 0f : pattern.weight;
        }

        // 미니 촌충이 이미 꽉 찼으면 생성 패턴은 고르지 않는다
        private bool CanUse(BossPattern pattern) =>
            IsUnlocked(pattern) && (pattern.state != BossStateType.Summon || (_summon != null && _summon.CanSummon));

        private bool IsUnlocked(BossPattern pattern) =>
            pattern.unlockHealth <= 0f || _health.Health <= _health.MaxHealth * pattern.unlockHealth;
    }
}
