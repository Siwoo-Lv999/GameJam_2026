using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba.States
{
    /// <summary>분리된 아메바들이 돌아가며 시간차를 두고 플레이어에게 위족을 뻗는다.</summary>
    public class AmoebaStabState : AmoebaState
    {
        private readonly AmoebaStabStateSO _data;

        private int _remainCount;
        private int _index;
        private float _nextTime;

        public AmoebaStabState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as AmoebaStabStateSO;
            Debug.Assert(_data != null, "Stab 상태에는 AmoebaStabStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _remainCount = _data.count;
            _index = Random.Range(0, _colony.PetalCount);
            _nextTime = Time.time;
        }

        protected override void OnUpdate()
        {
            if (_boss.Target == null)
            {
                _boss.ChangeState(BossStateType.Idle);
                return;
            }

            if (_remainCount > 0)
                TryStab();
            else if (!_colony.IsAllIdle)
                _nextTime = Time.time + _data.recoverTime;
            else if (Time.time >= _nextTime)
                _boss.ChangeState(BossStateType.Idle);
        }

        private void TryStab()
        {
            AmoebaCell petal = _colony.GetPetal(_index);
            if (!petal.IsAlive)
            {
                _index = (_index + 1) % _colony.PetalCount;
                return;
            }

            if (Time.time < _nextTime || !petal.IsIdle) return;

            petal.GetTentacle(0).Stab(_data.stab, _boss.Target);
            _index = (_index + 1) % _colony.PetalCount;
            _remainCount--;
            _nextTime = Time.time + _data.interval;
        }
    }
}
