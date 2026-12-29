using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan.States
{
    /// <summary>꼬리를 뻗어 들었다가 몸 둘레를 크게 휘두른다.</summary>
    public class TupanSweepState : TupanState
    {
        private readonly TupanSweepStateSO _data;

        private float _endTime;

        public TupanSweepState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TupanSweepStateSO;
            Debug.Assert(_data != null, "Sweep 상태에는 TupanSweepStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            // 플레이어 반대편에서 시작해 어느 쪽으로 돌지 보고 피할 수 있게 한다
            Vector2 toTarget = _boss.Target != null ? (Vector2)_boss.Target.position - _body.Position : Vector2.down;
            float angle = Mathf.Atan2(-toTarget.y, -toTarget.x) * Mathf.Rad2Deg;
            float side = Random.value < 0.5f ? -1f : 1f;

            _body.Tail.Swing(_data.swing, angle, _data.arc * side);
            _body.Warn(_data.warningColor, _data.swing.readyTime);
            _endTime = Time.time + _data.recoverTime;
        }

        protected override void OnUpdate()
        {
            if (!_body.Tail.IsIdle)
                _endTime = Time.time + _data.recoverTime;
            else if (Time.time >= _endTime)
                _boss.ChangeState(BossStateType.Idle);
        }
    }
}
