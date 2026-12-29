using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet.States
{
    /// <summary>
    /// 예고 → 빨아들이기 → 입을 다물고 바로 포효로 이어진다. 입에 닿으면 물고 뱉어 낸다.
    /// 빨아들이는 동안 입안을 갈고리로 뚫으면 체해서 무너진다.
    /// </summary>
    public class TrumpetSuctionState : TrumpetState
    {
        private enum Phase { Warning, Suction, Close }

        private readonly TrumpetSuctionStateSO _data;
        private readonly SuctionModule _suction;

        private Phase _phase;
        private float _phaseEndTime;

        public TrumpetSuctionState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TrumpetSuctionStateSO;
            Debug.Assert(_data != null, "Suction 상태에는 TrumpetSuctionStateSO를 넣어야 한다.");

            _suction = _boss.GetModule<SuctionModule>();
        }

        public override void Enter()
        {
            _phase = Phase.Warning;
            float warningTime = Hurry(_data.warningTime);
            _phaseEndTime = Time.time + warningTime;
            _boss.Group.Suctioner = _boss;
            _body.Play(TrumpetClip.SuctionReady, warningTime);
            _warning.Play(_data.warningColor);
        }

        protected override void OnUpdate()
        {
            if (_phase != Phase.Close)
                AimAtTarget();

            if (_phase == Phase.Suction && _suction.Bitten != null)
            {
                Bite();
                return;
            }

            if (Time.time < _phaseEndTime) return;

            switch (_phase)
            {
                case Phase.Warning:
                    StartSuction();
                    break;
                case Phase.Suction:
                    StartClose();
                    break;
                case Phase.Close:
                    _boss.ChangeState(BossStateType.Roar);
                    break;
            }
        }

        private void StartSuction()
        {
            _phase = Phase.Suction;
            _phaseEndTime = Time.time + _data.suctionTime;
            _warning.Stop();
            _suction.Play();
            SetExposed(true);
            _body.Play(TrumpetClip.Suction);
            _body.TurnMultiplier = _data.suctionTurn;
            _body.SwayMultiplier = 0f;
        }

        private void Bite()
        {
            BossSfx.Hit(_suction.Bitten, _data.biteDamage, BossSound.StSuctionHit);
            ConeArea.Knockback(_suction.Bitten, _body.MouthDirection * _data.spitOutSpeed + Vector2.up * 6f);
            StartClose();
        }

        private void StartClose()
        {
            _phase = Phase.Close;
            _phaseEndTime = Time.time + _data.closeTime;
            _suction.Stop();
            SetExposed(false);
            _body.Play(TrumpetClip.SuctionEnd, _data.closeTime);
        }

        public override void Exit()
        {
            base.Exit();
            _suction.Stop();
            SetExposed(false);
            _boss.Group.Suctioner = null;
        }
    }
}
