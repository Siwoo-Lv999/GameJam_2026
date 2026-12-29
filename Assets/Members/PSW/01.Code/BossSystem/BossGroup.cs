using System;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>한 전투에 속한 보스들. 분열한 보스가 전부 죽어야 전투가 끝난다.</summary>
    public class BossGroup
    {
        public event Action OnDefeated;

        /// <summary>지금 빨아들이는 중인 보스. 둘이 동시에 빨아들이지 않게 한다</summary>
        public Boss Suctioner { get; set; }

        /// <summary>체력에 곱하는 값. 분열하거나 다음 페이즈로 이어진 보스도 이어받는다</summary>
        public float HealthScale { get; set; } = 1f;

        public bool IsDefeated => _aliveCount <= 0;
        public bool IsLastOne => _aliveCount == 1;

        private int _aliveCount;

        public void Add() => _aliveCount++;

        public void Remove()
        {
            _aliveCount--;
            if (_aliveCount == 0)
                OnDefeated?.Invoke();
        }
    }
}
