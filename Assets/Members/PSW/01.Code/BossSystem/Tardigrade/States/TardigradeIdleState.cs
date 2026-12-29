using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade.States
{
    /// <summary>플레이어를 쫓아 걸으며 다음 공격을 고른다.</summary>
    public class TardigradeIdleState : TardigradeState
    {
        private readonly TardigradeIdleStateSO _data;
        private readonly PatternModule _pattern;

        private float _endTime;

        public TardigradeIdleState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TardigradeIdleStateSO;
            Debug.Assert(_data != null, "Idle 상태에는 TardigradeIdleStateSO를 넣어야 한다.");

            _pattern = _boss.GetModule<PatternModule>();
        }

        public override void Enter()
        {
            _endTime = Time.time + Random.Range(_data.idleTime.x, _data.idleTime.y);
            _body.Play(TardigradeClip.Idle);
        }

        protected override void OnUpdate()
        {
            if (_boss.Target == null || !_body.IsGrounded) return;

            float distance = Mathf.Abs(_boss.Target.position.x - _body.Position.x);
            FaceTarget();
            _body.Walk(distance > _data.stopDistance ? _data.walkSpeed * _body.Facing : 0f);

            if (Time.time >= _endTime)
                _boss.ChangeState(_pattern.PickNext(distance).state);
        }
    }
}
