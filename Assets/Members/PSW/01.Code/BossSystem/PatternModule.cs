using System;
using _LumenLib.ModuleSystem;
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

        public bool IsInRange(float distance) => distance >= minDistance && distance <= maxDistance;
    }

    /// <summary>다음에 쓸 공격을 가중치 랜덤으로 고른다. 직전 공격은 빼고 고른다.</summary>
    public class PatternModule : MonoModule
    {
        [field: SerializeField] public float AttackInterval { get; private set; } = 3f;
        [SerializeField] private BossPattern[] patterns;

        private int _lastIndex = -1;

        public BossPattern PickNext()
        {
            float total = 0f;
            for (int i = 0; i < patterns.Length; i++)
                total += GetWeight(i);

            float random = UnityEngine.Random.value * total;
            int picked = Mathf.Max(_lastIndex, 0);

            for (int i = 0; i < patterns.Length; i++)
            {
                float weight = GetWeight(i);
                if (weight <= 0f) continue;

                picked = i;
                random -= weight;
                if (random <= 0f) break;
            }

            _lastIndex = picked;
            return patterns[picked];
        }

        private float GetWeight(int index) => index == _lastIndex ? 0f : patterns[index].weight;
    }
}
