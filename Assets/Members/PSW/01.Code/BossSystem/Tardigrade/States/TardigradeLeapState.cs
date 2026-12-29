using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade.States
{
    /// <summary>플레이어 위치를 조준한 뒤 높이 뛰어올라 그 자리를 덮친다. 떨어질 자리는 바닥에 표시되고, 착지하면 잠깐 약점을 드러낸다.</summary>
    public class TardigradeLeapState : TardigradeState
    {
        private enum Phase { Aim, Up, Down, Recover }

        private readonly TardigradeLeapStateSO _data;

        private Phase _phase;
        private float _phaseEndTime;
        private float _landingX;

        public TardigradeLeapState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TardigradeLeapStateSO;
            Debug.Assert(_data != null, "Leap 상태에는 TardigradeLeapStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _phase = Phase.Aim;
            _phaseEndTime = Time.time + _data.aimTime;
            _landingX = _body.Position.x;
            _body.Play(TardigradeClip.LeapReady, _data.aimTime);
            _body.Warn(_data.warningColor, _data.aimTime);
        }

        protected override void OnUpdate()
        {
            switch (_phase)
            {
                case Phase.Aim:
                    Aim();
                    if (Time.time >= _phaseEndTime && _body.IsGrounded) Jump();
                    break;
                case Phase.Up:
                    if (_body.IsGrounded) Land();
                    else if (_body.IsFalling) Fall();
                    break;
                case Phase.Down:
                    if (_body.IsGrounded) Land();
                    break;
                case Phase.Recover:
                    if (Time.time >= _phaseEndTime) _boss.ChangeState(BossStateType.Idle);
                    break;
            }
        }

        private void Aim()
        {
            if (_boss.Target != null) _landingX = _boss.Target.position.x;
            _body.Face(_landingX);
            _body.ShowMark(_landingX, false);
        }

        private void Jump()
        {
            _phase = Phase.Up;
            _body.ShowMark(_landingX, true);
            _body.Play(TardigradeClip.LeapUp);
            BossSfx.Play(BossSound.TdJump);
            _body.LeapTo(_landingX, _data.airTime);
        }

        private void Fall()
        {
            _phase = Phase.Down;
            _body.Play(TardigradeClip.LeapDown);
        }

        private void Land()
        {
            _phase = Phase.Recover;
            _phaseEndTime = Time.time + _data.recoverTime;
            _body.HideMark();
            _body.Play(TardigradeClip.Land);
            BossSfx.Play(BossSound.TdLand);
            _body.PlayNext(TardigradeClip.Idle);
            _stagger.SetExposed(true);

            // 맞은 쪽 바깥으로 밀어낸다
            float side = _boss.Target != null && _boss.Target.position.x < _body.Position.x ? -1f : 1f;
            BoxHit.TryHit(_body.Position + Vector2.up * (_data.hitSize.y * 0.5f), _data.hitSize, _body.TargetMask,
                _data.damage, new Vector2(_data.knockback.x * side, _data.knockback.y));
        }
    }
}
