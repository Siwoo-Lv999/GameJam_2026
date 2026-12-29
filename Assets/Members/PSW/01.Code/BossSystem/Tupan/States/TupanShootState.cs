using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan.States
{
    /// <summary>머리의 꼭짓점 세 곳에서 차례로 플레이어를 조준해 쏜다.</summary>
    public class TupanShootState : TupanState
    {
        private readonly TupanShootStateSO _data;
        private readonly VertexShootModule _shoot;

        private int _shotCount;
        private float _chargeStartTime;

        public TupanShootState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TupanShootStateSO;
            Debug.Assert(_data != null, "Shoot 상태에는 TupanShootStateSO를 넣어야 한다.");

            _shoot = _boss.GetModule<VertexShootModule>();
        }

        public override void Enter()
        {
            _shotCount = 0;
            _chargeStartTime = Time.time;
        }

        protected override void OnUpdate()
        {
            float time = Time.time - _chargeStartTime;

            if (_boss.Target == null || _shotCount >= _data.roundCount * _shoot.VertexCount)
            {
                if (time >= _data.recoverTime)
                    _boss.ChangeState(BossStateType.Idle);
                return;
            }

            int index = _shotCount % _shoot.VertexCount;
            float progress = time / Mathf.Max(_data.chargeTime, 0.01f);
            _shoot.SetCharge(index, progress);
            if (progress < 1f) return;

            _shoot.Fire(index, _boss.Target.position, _data.speed, _data.damage);
            _shotCount++;
            _chargeStartTime = Time.time;
        }

        public override void Exit()
        {
            base.Exit();
            _shoot.ClearCharge();
        }
    }
}
