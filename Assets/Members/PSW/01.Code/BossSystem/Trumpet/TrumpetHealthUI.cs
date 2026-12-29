using System.Collections.Generic;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet
{
    /// <summary>분열한 나팔벌레들의 체력을 체력바 하나에 모아 보여 준다. 앞으로 분열해서 나올 몸의 체력까지 센다.</summary>
    public class TrumpetHealthUI : BossHealthUI
    {
        private readonly List<SplitModule> _parts = new();
        private float _totalHealth;

        protected override float Ratio
        {
            get
            {
                float remain = 0f;
                foreach (SplitModule part in _parts)
                    remain += part.RemainHealth;

                return _totalHealth > 0f ? remain / _totalHealth : 0f;
            }
        }

        /// <summary>처음 넣은 몸의 전체 체력이 가득 찬 체력바가 된다.</summary>
        public void Add(SplitModule part)
        {
            if (_parts.Count == 0 && _totalHealth <= 0f)
                _totalHealth = part.TotalHealth;

            _parts.Add(part);
        }

        /// <summary>남은 몸이 없으면 체력바도 없앤다.</summary>
        public void Remove(SplitModule part)
        {
            if (_parts.Remove(part) && _parts.Count == 0)
                Destroy(gameObject);
        }

        public void ShowDamage() => HandleDamage();
    }
}
