using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade.States
{
    /// <summary>몸을 낮췄다가 플레이어 쪽으로 돌진한다. 벽에 부딪히면 비틀거리며 약점을 드러낸다. 내려찍기에서 이어지면 더 빨리 출발한다.</summary>
    public class TardigradeChargeState : TardigradeState
    {
        private enum Phase { Ready, Dash, Recover }

        private const float StunShake = 0.05f;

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
            float readyTime = _boss.PreviousState == BossStateType.Stomp ? _data.comboReadyTime : _data.readyTime;

            _phase = Phase.Ready;
            _phaseEndTime = Time.time + readyTime;
            _hasHit = false;
            FaceTarget();
            _body.Play(TardigradeClip.ChargeReady, readyTime);
            _body.Warn(_data.warningColor, readyTime);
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

        public override void Exit()
        {
            base.Exit();
            BossSfx.Stop(BossSound.TdDashAccel, 0.05f);
        }

        private void StartDash()
        {
            _phase = Phase.Dash;
            _startX = _body.Position.x;
            // 무언가에 막혀 나아가지 못해도 언젠가는 끝난다
            _phaseEndTime = Time.time + _data.distance / _data.speed * 2f;
            _body.Play(TardigradeClip.Charge);
            _body.Walk(_data.speed * _body.Facing);
            BossSfx.Play(BossSound.TdDashAccel);
        }

        private void UpdateDash()
        {
            if (!_hasHit)
                _hasHit = BoxHit.TryHit(_body.Position + Vector2.up * (_data.hitSize.y * 0.5f), _data.hitSize, _body.TargetMask,
                    _data.damage, new Vector2(_data.knockback.x * _body.Facing, _data.knockback.y));

            if (_body.IsAtWall(_body.Facing))
            {
                BossSfx.Play(BossSound.TdWall);
                HitWall();
                return;
            }

            if (Mathf.Abs(_body.Position.x - _startX) < _data.distance && Time.time < _phaseEndTime) return;

            Recover();
        }

        private void Recover()
        {
            EndDash(_data.recoverTime);
            _body.Play(TardigradeClip.Idle);
        }

        private void HitWall()
        {
            EndDash(_data.wallStunTime);
            _body.Play(TardigradeClip.Land);
            _body.PlayNext(TardigradeClip.Idle);
            _body.SetShake(StunShake);
            _stagger.SetExposed(true);
        }

        private void EndDash(float recoverTime)
        {
            _phase = Phase.Recover;
            _phaseEndTime = Time.time + recoverTime;
            BossSfx.Stop(BossSound.TdDashAccel);
            _body.Stop();
        }
    }
}
