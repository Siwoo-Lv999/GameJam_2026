using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet.States
{
    /// <summary>부풀며 예고 → 삼킨 미생물을 포물선으로 여러 번 뱉기 → 후딜.</summary>
    public class TrumpetSpitState : TrumpetState
    {
        private enum Phase { Warning, Spit, Recover }

        private readonly TrumpetSpitStateSO _data;
        private readonly ShootModule _shoot;

        private Phase _phase;
        private float _nextTime;
        private int _remainCount;

        public TrumpetSpitState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TrumpetSpitStateSO;
            Debug.Assert(_data != null, "Spit 상태에는 TrumpetSpitStateSO를 넣어야 한다.");

            _shoot = _boss.GetModule<ShootModule>();
        }

        public override void Enter()
        {
            _phase = Phase.Warning;
            float warningTime = Hurry(_data.warningTime);
            _nextTime = Time.time + warningTime;
            _remainCount = _data.volleyCount;
            _body.Play(TrumpetClip.SpitReady, warningTime);
            _body.TurnMultiplier = 4f;
            _body.SwayMultiplier = 0f;
            _warning.Play(_data.warningColor);
        }

        protected override void OnUpdate()
        {
            if (_boss.Target != null && _phase != Phase.Recover)
                _body.Aim(GetVelocity());

            if (Time.time < _nextTime) return;

            switch (_phase)
            {
                case Phase.Warning:
                    _warning.Stop();
                    _phase = Phase.Spit;
                    break;
                case Phase.Spit:
                    SpitVolley();
                    break;
                case Phase.Recover:
                    if (!TryCombo())
                        _boss.ChangeState(BossStateType.Idle);
                    break;
            }
        }

        private float GetFlightTime()
        {
            float distance = Vector2.Distance(_boss.Target.position, _body.MouthPosition);
            return Mathf.Lerp(_data.flightTime.x, _data.flightTime.y, distance / 20f);
        }

        private Vector2 GetVelocity() =>
            ShootModule.GetLobVelocity(_body.MouthPosition, _boss.Target.position, GetFlightTime(), _data.gravity);

        private void SpitVolley()
        {
            _remainCount--;
            BossSfx.Play(BossSound.StSpit);

            bool isDone = _remainCount <= 0;
            float delay = Hurry(isDone ? _data.recoverTime : _data.volleyInterval);
            _nextTime = Time.time + delay;

            // 입을 벌려 뱉은 뒤, 남은 시간에 다시 부풀거나 입을 다문다
            _body.Play(TrumpetClip.Spit, delay * 0.5f);
            _body.PlayNext(isDone ? TrumpetClip.SpitEnd : TrumpetClip.SpitReady, delay * 0.5f);

            if (_boss.Target != null)
            {
                _shoot.Lob(_boss.Target.position, _data.projectileCount, _data.spacing, GetFlightTime(), _data.gravity,
                    _data.damage, _data.splitCount, _data.splitSpacing);
            }

            if (isDone)
                _phase = Phase.Recover;
        }
    }
}
