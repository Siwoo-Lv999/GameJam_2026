using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba.States
{
    /// <summary>본체에서 떨어진 아메바들이 차례로 플레이어를 향해 빠르게 돌진했다가 제자리로 돌아간다.</summary>
    public class AmoebaRushState : AmoebaState
    {
        private enum Phase { None, Ready, Dash }

        private class Runner
        {
            public Phase phase;
            public Vector2 position;
            public Vector2 direction;
            public float readyEndTime;
            public float remainDistance;
        }

        private readonly AmoebaRushStateSO _data;
        private readonly Runner[] _runners;

        private int _remainCount;
        private int _index;
        private float _nextTime;
        private float _endTime;

        public AmoebaRushState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as AmoebaRushStateSO;
            Debug.Assert(_data != null, "Rush 상태에는 AmoebaRushStateSO를 넣어야 한다.");

            _runners = new Runner[_colony.PetalCount];
            for (int i = 0; i < _runners.Length; i++)
                _runners[i] = new Runner();
        }

        public override void Enter()
        {
            foreach (Runner runner in _runners)
                runner.phase = Phase.None;

            _remainCount = _colony.AliveCount * _data.countPerPetal;
            _index = Random.Range(0, _runners.Length);
            _nextTime = Time.time;
            _colony.SetFollowTime(_data.returnTime);
        }

        protected override void OnUpdate()
        {
            if (_boss.Target == null)
            {
                _boss.ChangeState(BossStateType.Idle);
                return;
            }

            bool isRushing = false;
            for (int i = 0; i < _runners.Length; i++)
            {
                UpdateRunner(i);
                isRushing |= _runners[i].phase != Phase.None;
            }

            if (_remainCount > 0)
                TryStart();
            else if (!isRushing && Time.time >= _endTime)
                _boss.ChangeState(BossStateType.Idle);

            if (_remainCount > 0 || isRushing)
                _endTime = Time.time + _data.recoverTime;
        }

        public override void Exit()
        {
            base.Exit();
            for (int i = 0; i < _runners.Length; i++)
                _colony.StopRush(i);
        }

        private void TryStart()
        {
            if (Time.time < _nextTime) return;

            int index = _index;
            _index = (_index + 1) % _runners.Length;

            AmoebaCell petal = _colony.GetPetal(index);
            Runner runner = _runners[index];
            if (!petal.IsAlive || runner.phase != Phase.None) return;

            _remainCount--;
            _nextTime = Time.time + _data.interval;

            runner.phase = Phase.Ready;
            runner.position = petal.Position;
            runner.readyEndTime = Time.time + _data.readyTime;
            petal.Warn(_data.warningColor, _data.readyTime);
        }

        private void UpdateRunner(int index)
        {
            Runner runner = _runners[index];
            if (runner.phase == Phase.None) return;

            AmoebaCell petal = _colony.GetPetal(index);
            if (!petal.IsAlive)
            {
                Stop(index);
                return;
            }

            if (runner.phase == Phase.Ready)
                Ready(index, runner, petal);
            else
                Dash(index, runner, petal);
        }

        private void Ready(int index, Runner runner, AmoebaCell petal)
        {
            Vector2 toTarget = (Vector2)_boss.Target.position - runner.position;
            float progress = 1f - (runner.readyEndTime - Time.time) / Mathf.Max(_data.readyTime, 0.01f);
            _colony.Rush(index, runner.position - toTarget.normalized * (_data.backDistance * Mathf.Clamp01(progress)));
            if (progress < 1f) return;

            runner.phase = Phase.Dash;
            runner.position = petal.Position;
            toTarget = (Vector2)_boss.Target.position - runner.position;
            runner.direction = toTarget.normalized;
            runner.remainDistance = toTarget.magnitude + _data.overshoot;
            petal.Squash(0.2f);
            BossSfx.Play(BossSound.CoAttachLaunch);
        }

        private void Dash(int index, Runner runner, AmoebaCell petal)
        {
            float step = Mathf.Min(_data.speed * Time.deltaTime, runner.remainDistance);
            runner.position += runner.direction * step;
            runner.remainDistance -= step;

            _colony.Rush(index, runner.position);
            petal.HitBody(_data.damage);

            if (runner.remainDistance <= 0f)
                Stop(index);
        }

        private void Stop(int index)
        {
            _runners[index].phase = Phase.None;
            _colony.StopRush(index);
        }
    }
}
