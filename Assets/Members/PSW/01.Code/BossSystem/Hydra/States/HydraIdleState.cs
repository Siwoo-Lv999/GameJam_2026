using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    /// <summary>촉수를 흔들며 기다리다가 다음 공격을 고른다.</summary>
    public class HydraIdleState : HydraState
    {
        private readonly HydraIdleStateSO _data;
        private readonly PatternModule _pattern;

        private float _endTime;

        public HydraIdleState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as HydraIdleStateSO;
            Debug.Assert(_data != null, "Idle 상태에는 HydraIdleStateSO를 넣어야 한다.");

            _pattern = _boss.GetModule<PatternModule>();
        }

        public override void Enter() => _endTime = Time.time + Random.Range(_data.idleTime.x, _data.idleTime.y);

        protected override void OnUpdate()
        {
            if (_boss.Target == null || Time.time < _endTime) return;

            float distance = Vector2.Distance(_boss.Target.position, _body.FootPosition);
            _boss.ChangeState(_pattern.PickNext(distance).state);
        }
    }
}
