using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.States
{
    /// <summary>예고하며 조준 → 산성 방울을 여러 번 발사 → 후딜. 후딜 대신 바로 돌진하기도 한다.</summary>
    public class BossShootState : BossState
    {
        private enum Phase { Warning, Shoot, Recover }

        private readonly BossShootStateSO _data;
        private readonly WarningModule _warning;
        private readonly ShootModule _shoot;

        private Phase _phase;
        private float _nextTime;
        private int _remainCount;

        public BossShootState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossShootStateSO;
            Debug.Assert(_data != null, "Shoot 상태에는 BossShootStateSO를 넣어야 한다.");

            _warning = _boss.GetModule<WarningModule>();
            _shoot = _boss.GetModule<ShootModule>();
        }

        public override void Enter()
        {
            _phase = Phase.Warning;
            _nextTime = Time.time + _data.warningTime;
            _remainCount = _data.volleyCount;
            _move.SpeedMultiplier = _data.aimSpeed;
            _move.TurnMultiplier = _data.aimTurn;
            _move.WiggleMultiplier = 0f;
            _warning.Play(_data.warningColor);
        }

        protected override void OnUpdate()
        {
            if (_phase != Phase.Recover && _boss.Target != null)
                _move.SetDirection((Vector2)_boss.Target.position - _move.HeadPosition);

            if (Time.time < _nextTime) return;

            switch (_phase)
            {
                case Phase.Warning:
                    _warning.Stop();
                    _phase = Phase.Shoot;
                    break;
                case Phase.Shoot:
                    ShootVolley();
                    break;
                case Phase.Recover:
                    _boss.ChangeState(BossStateType.Chase);
                    break;
            }
        }

        private void ShootVolley()
        {
            _shoot.Shoot(_data.projectileCount, _data.spreadAngle, _data.projectileSpeed, _data.damage);
            BossSfx.Play(BossSound.TaAcid);
            _remainCount--;

            bool isDone = _remainCount <= 0;
            if (isDone && TryFollowCharge(_data.chargeChance)) return;

            _nextTime = Time.time + (isDone ? _data.recoverTime : _data.volleyInterval);
            if (isDone)
                _phase = Phase.Recover;
        }

        // 그로기나 사망으로 중간에 끊겨도 원래 상태로 돌려놓는다
        public override void Exit()
        {
            _warning.Stop();
            _move.SpeedMultiplier = 1f;
            _move.TurnMultiplier = 1f;
            _move.WiggleMultiplier = 1f;
        }
    }
}
