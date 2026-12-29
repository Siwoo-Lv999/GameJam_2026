using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan.States
{
    /// <summary>부하들이 모서리로 물러나고, 보스는 낮게 내려와 공격하지 않고 쉰다. 다 쉬면 부하들이 다시 쫓아간다.</summary>
    public class TupanRestState : TupanState
    {
        private readonly TupanRestStateSO _data;
        private readonly MinionModule _minion;

        private float _endTime;

        public TupanRestState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TupanRestStateSO;
            Debug.Assert(_data != null, "Rest 상태에는 TupanRestStateSO를 넣어야 한다.");

            _minion = _boss.GetModule<MinionModule>();
        }

        public override void Enter()
        {
            _endTime = Time.time + _data.restTime;
            _minion.MoveToCorners();

            Rect area = _body.MoveArea;
            if (area.height > 0f)
                _body.MoveTo(new Vector2(area.center.x, area.yMin + _data.height), _data.moveSpeed);
        }

        protected override void OnUpdate()
        {
            if (Time.time < _endTime) return;

            _minion.StartChase();
            _boss.ChangeState(BossStateType.Idle);
        }
    }
}
