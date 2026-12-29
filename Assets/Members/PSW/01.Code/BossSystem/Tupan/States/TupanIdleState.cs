using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan.States
{
    /// <summary>플레이어 둘레를 떠다니며 다음 공격을 고른다. 부하가 전부 터지면 다시 만들어 화면을 가린다.</summary>
    public class TupanIdleState : TupanState
    {
        private readonly TupanIdleStateSO _data;
        private readonly PatternModule _pattern;
        private readonly MinionModule _minion;

        private float _endTime;

        public TupanIdleState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TupanIdleStateSO;
            Debug.Assert(_data != null, "Idle 상태에는 TupanIdleStateSO를 넣어야 한다.");

            _pattern = _boss.GetModule<PatternModule>();
            _minion = _boss.GetModule<MinionModule>();
        }

        public override void Enter() => _endTime = Time.time + Random.Range(_data.idleTime.x, _data.idleTime.y);

        protected override void OnUpdate()
        {
            if (_boss.Target == null) return;

            Vector2 target = _boss.Target.position;
            _body.Drift(target);

            if (Time.time < _endTime) return;

            if (_minion.IsAllPopped)
            {
                _boss.ChangeState(BossStateType.Blind);
                return;
            }

            _boss.ChangeState(_pattern.PickNext(Vector2.Distance(target, _body.Position)).state);
        }
    }
}
