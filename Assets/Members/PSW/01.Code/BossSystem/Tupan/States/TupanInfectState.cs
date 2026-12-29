using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.BossSystem.Amoeba;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan.States
{
    /// <summary>모서리에 잠든 아메바에게 다가가 꼬리로 찔러 깨운다.</summary>
    public class TupanInfectState : TupanState
    {
        private const float ArriveDistance = 1f;
        // 꼬리 끝이 이만큼 가까워지면 찌른 것으로 본다
        private const float TouchDistance = 1f;

        private readonly TupanInfectStateSO _data;
        private readonly InfectModule _infect;

        private AmoebaCell _cell;
        private Vector2 _stabPoint;
        private float _endTime;
        private bool _isStabbing;

        public TupanInfectState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TupanInfectStateSO;
            Debug.Assert(_data != null, "Infect 상태에는 TupanInfectStateSO를 넣어야 한다.");

            _infect = _boss.GetModule<InfectModule>();
        }

        public override void Enter()
        {
            _isStabbing = false;
            _cell = _infect.FindDormant(_body.Position);
            if (_cell == null) return;

            // 방 안쪽에서 모서리를 바라보고 선다
            Vector2 inside = _body.MoveArea.width > 0f ? _body.MoveArea.center : _body.Position;
            _stabPoint = _cell.Position + (inside - _cell.Position).normalized * _data.stabDistance;
            _endTime = Time.time + _data.approachTimeout;
        }

        protected override void OnUpdate()
        {
            if (_cell == null)
            {
                _boss.ChangeState(BossStateType.Idle);
                return;
            }

            if (!_isStabbing)
                Approach();
            else if (!_body.Tail.IsIdle)
            {
                _endTime = Time.time + _data.recoverTime;
                if (Vector2.Distance(_body.Tail.TipPosition, _cell.Position) <= TouchDistance)
                    _infect.Activate(_cell);
            }
            else if (Time.time >= _endTime)
                _boss.ChangeState(BossStateType.Idle);
        }

        private void Approach()
        {
            _body.MoveTo(_stabPoint, _data.approachSpeed);
            if (!_body.IsNear(_stabPoint, ArriveDistance) && Time.time < _endTime) return;

            _isStabbing = true;
            _body.Stop();
            _body.Tail.Stab(_data.stab, _cell.Position);
        }
    }
}
