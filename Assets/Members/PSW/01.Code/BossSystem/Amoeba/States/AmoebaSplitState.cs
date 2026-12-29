using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba.States
{
    /// <summary>움츠렸다가 주변 아메바들이 상하좌우로 튀어나간다. 튀어나가는 몸에 닿으면 맞고, 이어서 플레이어에게 돌진한다.</summary>
    public class AmoebaSplitState : AmoebaState
    {
        private readonly AmoebaSplitStateSO _data;

        private float _readyEndTime;
        private float _splitTime;
        private bool _isSplit;

        public AmoebaSplitState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as AmoebaSplitStateSO;
            Debug.Assert(_data != null, "Split 상태에는 AmoebaSplitStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _isSplit = false;
            _readyEndTime = Time.time + _data.readyTime;
            _colony.Warn(_data.warningColor, _data.readyTime);
        }

        protected override void OnUpdate()
        {
            if (!_isSplit)
            {
                float progress = 1f - (_readyEndTime - Time.time) / Mathf.Max(_data.readyTime, 0.01f);
                _colony.JoinScale = Mathf.SmoothStep(1f, _data.readyScale, progress);

                if (progress >= 1f)
                    StartSplit();
                return;
            }

            float time = Time.time - _splitTime;
            if (time < _data.hitTime)
            {
                for (int i = 0; i < _colony.PetalCount; i++)
                    if (_colony.GetPetal(i).IsAlive) _colony.GetPetal(i).HitBody(_data.damage);
            }
            else if (time >= _data.hitTime + _data.recoverTime)
                _boss.ChangeState(BossStateType.Rush);
        }

        public override void Exit()
        {
            base.Exit();
            _colony.JoinScale = 1f;
        }

        private void StartSplit()
        {
            _isSplit = true;
            _splitTime = Time.time;
            _colony.Split(_data.splitTime);
            BossSfx.Play(BossSound.CoSplit);
            _colony.Squash(0.2f);
        }
    }
}
