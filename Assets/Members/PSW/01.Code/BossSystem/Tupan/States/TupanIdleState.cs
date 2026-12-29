using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan.States
{
    /// <summary>플레이어 둘레를 떠다니며 다음 공격을 고른다. 때가 되면 공격 대신 모서리의 아메바를 깨우러 간다.</summary>
    public class TupanIdleState : TupanState
    {
        private readonly TupanIdleStateSO _data;
        private readonly PatternModule _pattern;
        private readonly InfectModule _infect;

        private float _endTime;
        private float _nextInfectTime;

        public TupanIdleState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TupanIdleStateSO;
            Debug.Assert(_data != null, "Idle 상태에는 TupanIdleStateSO를 넣어야 한다.");

            _pattern = _boss.GetModule<PatternModule>();
            _infect = _boss.GetModule<InfectModule>();
        }

        public override void Enter() => _endTime = Time.time + Random.Range(_data.idleTime.x, _data.idleTime.y);

        protected override void OnUpdate()
        {
            if (_boss.Target == null) return;

            Vector2 target = _boss.Target.position;
            _body.Drift(target);

            if (Time.time < _endTime) return;

            if (Time.time >= _nextInfectTime && _infect.HasDormant)
            {
                _nextInfectTime = Time.time + _data.infectInterval;
                _boss.ChangeState(BossStateType.Infect);
                return;
            }

            _boss.ChangeState(_pattern.PickNext(Vector2.Distance(target, _body.Position)).state);
        }
    }
}
