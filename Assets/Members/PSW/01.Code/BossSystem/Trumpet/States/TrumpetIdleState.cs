using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet.States
{
    /// <summary>플레이어를 바라보며 흔들리다가 거리에 맞는 다음 공격을 고른다.</summary>
    public class TrumpetIdleState : TrumpetState
    {
        private readonly TrumpetIdleStateSO _data;
        private readonly PatternModule _pattern;

        private float _endTime;

        public TrumpetIdleState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TrumpetIdleStateSO;
            Debug.Assert(_data != null, "Idle 상태에는 TrumpetIdleStateSO를 넣어야 한다.");

            _pattern = _boss.GetModule<PatternModule>();
        }

        public override void Enter()
        {
            _endTime = Time.time + Random.Range(_data.idleTime.x, _data.idleTime.y);
            _body.Play(TrumpetClip.Idle);
        }

        protected override void OnUpdate()
        {
            if (_boss.Target == null) return;

            AimAtTarget();
            if (Time.time < _endTime) return;

            // 분열한 짝이 빨아들이는 동안에는 뱉어서 압박한다
            if (_boss.Group.Suctioner != null)
            {
                _boss.ChangeState(BossStateType.Spit);
                return;
            }

            float distance = Vector2.Distance(_boss.Target.position, _body.FootPosition);
            _boss.ChangeState(_pattern.PickNext(distance).state);
        }
    }
}
