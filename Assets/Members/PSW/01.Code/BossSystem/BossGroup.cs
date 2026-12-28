using System;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>한 전투에 속한 보스들. 분열한 보스가 전부 죽어야 전투가 끝난다.</summary>
    public class BossGroup
    {
        public event Action OnDefeated;

        /// <summary>지금 빨아들이는 중인 보스. 둘이 동시에 빨아들이지 않게 한다</summary>
        public Boss Suctioner { get; set; }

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
