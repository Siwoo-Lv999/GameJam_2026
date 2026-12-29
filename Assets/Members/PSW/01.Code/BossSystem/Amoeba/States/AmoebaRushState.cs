using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba.States
{
    /// <summary>본체에서 떨어진 아메바들이 한 마리씩 순서대로 플레이어에게 돌진한다. 앞 아메바의 돌진이 끝나야 다음 아메바가 나선다.</summary>
    public class AmoebaRushState : AmoebaState
    {
        private enum Phase { Wait, Ready, Dash }

        private readonly AmoebaRushStateSO _data;

        private Phase _phase;
        private float _phaseEndTime;
        private int _turn;
        private int _index;
        private Vector2 _position;
        private Vector2 _direction;
        private float _remainDistance;

        public AmoebaRushState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as AmoebaRushStateSO;
            Debug.Assert(_data != null, "Rush 상태에는 AmoebaRushStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _turn = 0;
            SetPhase(Phase.Wait, 0f);
            _colony.SetFollowTime(_data.returnTime);
        }

        protected override void OnUpdate()
        {
            if (_boss.Target == null)
            {
                _boss.ChangeState(BossStateType.Idle);
                return;
            }

            // 돌진하던 아메바가 잡히면 바로 다음 아메바에게 넘긴다
            if (_phase != Phase.Wait && !_colony.GetPetal(_index).IsAlive)
                Finish();

            switch (_phase)
            {
                case Phase.Wait:
                    Wait();
                    break;
                case Phase.Ready:
                    Ready(_colony.GetPetal(_index));
                    break;
                case Phase.Dash:
                    Dash(_colony.GetPetal(_index));
                    break;
            }
        }

        public override void Exit()
        {
            base.Exit();
            _colony.StopRush(_index);
        }

        private void Wait()
        {
            // 잡힌 아메바의 차례는 건너뛴다
            int turnCount = _colony.PetalCount * _data.countPerPetal;
            while (_turn < turnCount && !_colony.GetPetal(_turn % _colony.PetalCount).IsAlive)
                _turn++;

            if (_turn >= turnCount)
            {
                if (Time.time >= _phaseEndTime + _data.recoverTime)
                    _boss.ChangeState(BossStateType.Idle);
                return;
            }

            if (Time.time < _phaseEndTime) return;

            _index = _turn % _colony.PetalCount;
            _turn++;

            AmoebaCell petal = _colony.GetPetal(_index);
            _position = petal.Position;
            petal.Warn(_data.warningColor, _data.readyTime);
            SetPhase(Phase.Ready, _data.readyTime);
        }

        private void Ready(AmoebaCell petal)
        {
            Vector2 toTarget = (Vector2)_boss.Target.position - _position;
            float progress = 1f - (_phaseEndTime - Time.time) / Mathf.Max(_data.readyTime, 0.01f);
            _colony.Rush(_index, _position - toTarget.normalized * (_data.backDistance * Mathf.Clamp01(progress)));
            if (progress < 1f) return;

            _position = petal.Position;
            toTarget = (Vector2)_boss.Target.position - _position;
            _direction = toTarget.normalized;
            _remainDistance = toTarget.magnitude + _data.overshoot;
            _phase = Phase.Dash;
            petal.Squash(0.2f);
            BossSfx.Play(BossSound.CoAttachLaunch);
        }

        private void Dash(AmoebaCell petal)
        {
            float step = Mathf.Min(_data.speed * Time.deltaTime, _remainDistance);
            _position += _direction * step;
            _remainDistance -= step;

            _colony.Rush(_index, _position);
            petal.HitBody(_data.damage);

            if (_remainDistance <= 0f)
                Finish();
        }

        private void Finish()
        {
            _colony.StopRush(_index);
            SetPhase(Phase.Wait, _data.interval);
        }

        private void SetPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
        }
    }
}
