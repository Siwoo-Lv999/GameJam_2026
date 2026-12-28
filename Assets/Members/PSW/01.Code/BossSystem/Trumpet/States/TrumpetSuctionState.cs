using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet.States
{
    /// <summary>예고 → 빨아들이기 → 바로 포효로 이어진다. 입에 닿으면 물고 뱉어 낸다.</summary>
    public class TrumpetSuctionState : TrumpetState
    {
        private readonly TrumpetSuctionStateSO _data;
        private readonly SuctionModule _suction;

        private bool _isSucking;
        private float _phaseEndTime;

        public TrumpetSuctionState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TrumpetSuctionStateSO;
            Debug.Assert(_data != null, "Suction 상태에는 TrumpetSuctionStateSO를 넣어야 한다.");

            _suction = _boss.GetModule<SuctionModule>();
        }

        public override void Enter()
        {
            _isSucking = false;
            _phaseEndTime = Time.time + _data.warningTime;
            _boss.Group.Suctioner = _boss;
            _body.SetStretch(0.8f, 1f);
            _warning.Play(_data.warningColor);
        }

        protected override void OnUpdate()
        {
            AimAtTarget();

            if (!_isSucking)
            {
                if (Time.time >= _phaseEndTime)
                    StartSuction();
                return;
            }

            if (_suction.Bitten != null)
                Bite();
            else if (Time.time >= _phaseEndTime)
                _boss.ChangeState(BossStateType.Roar);
        }

        private void StartSuction()
        {
            _isSucking = true;
            _phaseEndTime = Time.time + _data.suctionTime;
            _warning.Stop();
            _suction.Play();
            _body.SetStretch(1.1f, 2f);
            _body.TurnMultiplier = _data.suctionTurn;
            _body.SwayMultiplier = 0f;
        }

        private void Bite()
        {
            _suction.Bitten.CastDamage(_data.biteDamage);
            ConeArea.Knockback(_suction.Bitten, _body.MouthDirection * _data.spitOutSpeed + Vector2.up * 6f);
            _boss.ChangeState(BossStateType.Roar);
        }

        public override void Exit()
        {
            base.Exit();
            _suction.Stop();
            _boss.Group.Suctioner = null;
        }
    }
}
