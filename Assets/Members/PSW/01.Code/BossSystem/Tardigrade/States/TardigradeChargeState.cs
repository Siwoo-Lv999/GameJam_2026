using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade.States
{
    /// <summary>몸을 낮췄다가 플레이어 쪽으로 돌진한다. 벽에 부딪히면 뒤집힌다.</summary>
    public class TardigradeChargeState : TardigradeState
    {
        private enum Phase { Ready, Dash, Recover }

        private readonly TardigradeChargeStateSO _data;

        private Phase _phase;
        private float _phaseEndTime;
        private float _startX;
        private bool _hasHit;

        public TardigradeChargeState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TardigradeChargeStateSO;
            Debug.Assert(_data != null, "Charge 상태에는 TardigradeChargeStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _phase = Phase.Ready;
            _phaseEndTime = Time.time + _data.readyTime;
            _hasHit = false;
            FaceTarget();
            _body.Play(TardigradeClip.ChargeReady, _data.readyTime);
            _body.Warn(_data.warningColor, _data.readyTime);
        }

        protected override void OnUpdate()
        {
            switch (_phase)
            {
                case Phase.Ready:
                    if (Time.time >= _phaseEndTime && _body.IsGrounded) StartDash();
                    break;
                case Phase.Dash:
                    UpdateDash();
                    break;
                case Phase.Recover:
                    if (Time.time >= _phaseEndTime) _boss.ChangeState(BossStateType.Idle);
                    break;
            }
        }

        private void StartDash()
        {
            _phase = Phase.Dash;
            _startX = _body.Position.x;
            // 기포에 막혀 제자리에 뜨더라도 언젠가는 끝난다
            _phaseEndTime = Time.time + _data.distance / _data.speed * 2f;
            _body.Play(TardigradeClip.Charge);
            _body.Walk(_data.speed * _body.Facing);
        }

        private void UpdateDash()
        {
            if (!_hasHit)
                _hasHit = BoxHit.TryHit(_body.Position + Vector2.up * (_data.hitSize.y * 0.5f), _data.hitSize, _body.TargetMask,
                    _data.damage, new Vector2(_data.knockback.x * _body.Facing, _data.knockback.y));

            if (_body.IsAtWall(_body.Facing))
            {
                _boss.ChangeState(BossStateType.Flip);
                return;
            }

            if (Mathf.Abs(_body.Position.x - _startX) < _data.distance && Time.time < _phaseEndTime) return;

            _phase = Phase.Recover;
            _phaseEndTime = Time.time + _data.recoverTime;
            _body.Stop();
            _body.Play(TardigradeClip.Idle);
        }
    }
}
