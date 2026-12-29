using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.States
{
    /// <summary>예고 → 랜덤한 마디에서 미니 촌충을 한 마리씩 생성 → 후딜.</summary>
    public class BossSummonState : BossState
    {
        private enum Phase { Warning, Summon, Recover }

        private readonly BossSummonStateSO _data;
        private readonly WarningModule _warning;
        private readonly SummonModule _summon;

        private Phase _phase;
        private float _nextTime;
        private int _remainCount;

        public BossSummonState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossSummonStateSO;
            Debug.Assert(_data != null, "Summon 상태에는 BossSummonStateSO를 넣어야 한다.");

            _warning = _boss.GetModule<WarningModule>();
            _summon = _boss.GetModule<SummonModule>();
        }

        public override void Enter()
        {
            _phase = Phase.Warning;
            _nextTime = Time.time + _data.warningTime;
            _remainCount = _data.summonCount;
            _move.SpeedMultiplier = _data.warningSpeed;
            _warning.Play(_data.warningColor);
        }

        protected override void OnUpdate()
        {
            if (Time.time < _nextTime) return;

            switch (_phase)
            {
                case Phase.Warning:
                    _warning.Stop();
                    _move.SpeedMultiplier = _data.summonSpeed;
                    _phase = Phase.Summon;
                    break;
                case Phase.Summon:
                    UpdateSummon();
                    break;
                case Phase.Recover:
                    _boss.ChangeState(BossStateType.Chase);
                    break;
            }
        }

        private void UpdateSummon()
        {
            _summon.Summon(_boss.Target);
            _remainCount--;

            bool isDone = _remainCount <= 0 || !_summon.CanSummon;
            _nextTime = Time.time + (isDone ? _data.recoverTime : _data.summonInterval);
            if (isDone)
                _phase = Phase.Recover;
        }

        // 그로기나 사망으로 중간에 끊겨도 원래 상태로 돌려놓는다
        public override void Exit()
        {
            _warning.Stop();
            _move.SpeedMultiplier = 1f;
        }
    }
}
