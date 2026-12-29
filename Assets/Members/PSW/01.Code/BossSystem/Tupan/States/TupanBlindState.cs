using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan.States
{
    /// <summary>부하를 다시 만들어 플레이어의 화면을 가린다. 가린 동안 조작이 반대로 바뀌고, 바닥에서 촉수가 찌른다.</summary>
    public class TupanBlindState : TupanState
    {
        private enum Phase { Gather, Cover, Stab }

        // 끝나면 바로 풀지만, 풀지 못하고 끊겨도 영영 뒤집혀 있지는 않게 한다
        private const float ReverseMargin = 3f;
        private const float HoverRatio = 0.8f;
        private const float HoverSpeed = 10f;

        private readonly TupanBlindStateSO _data;
        private readonly MinionModule _minion;
        private readonly FloorStabModule _floor;
        private readonly ReverseModule _reverse;

        private Phase _phase;
        private float _phaseEndTime;
        private int _remainCount;

        public TupanBlindState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TupanBlindStateSO;
            Debug.Assert(_data != null, "Blind 상태에는 TupanBlindStateSO를 넣어야 한다.");

            _minion = _boss.GetModule<MinionModule>();
            _floor = _boss.GetModule<FloorStabModule>();
            _reverse = _boss.GetModule<ReverseModule>();
        }

        public override void Enter()
        {
            _remainCount = _data.volleyCount;
            SetPhase(Phase.Gather, _data.gatherTime);
            _minion.Summon();

            Rect area = _body.MoveArea;
            if (area.height > 0f)
                _body.MoveTo(new Vector2(area.center.x, Mathf.Lerp(area.yMin, area.yMax, HoverRatio)), HoverSpeed);
        }

        protected override void OnUpdate()
        {
            if (_boss.Target == null)
            {
                _boss.ChangeState(BossStateType.Rest);
                return;
            }

            switch (_phase)
            {
                case Phase.Gather:
                    // 꼬리가 땅속으로 들어간 것처럼 보이게 한다
                    _body.SetTailScale((_phaseEndTime - Time.time) / Mathf.Max(_data.gatherTime, 0.01f));
                    if (Time.time >= _phaseEndTime)
                        Cover();
                    break;
                case Phase.Cover:
                    if (Time.time >= _phaseEndTime)
                        SetPhase(Phase.Stab, 0f);
                    break;
                case Phase.Stab:
                    Stab();
                    break;
            }
        }

        public override void Exit()
        {
            base.Exit();
            _reverse.Clear();
            _floor.CancelAll();
            _body.SetTailScale(1f);
        }

        private void Cover()
        {
            SetPhase(Phase.Cover, _data.coverTime);
            _minion.Cover();

            if (!_boss.Target.TryGetComponent(out HealthModule target)) return;

            float stabTime = _data.stab.aimTime + _data.stab.lockTime + _data.stab.holdTime;
            _reverse.Apply(target, _data.coverTime + _data.volleyCount * _data.volleyInterval + stabTime + _data.recoverTime + ReverseMargin);
        }

        private void Stab()
        {
            if (_remainCount > 0)
            {
                if (Time.time < _phaseEndTime) return;

                _floor.Stab(_data.stab, _boss.Target.position, _data.spikeCount, _data.spikeSpacing);
                _remainCount--;
                _phaseEndTime = Time.time + _data.volleyInterval;
            }
            else if (_floor.IsBusy)
                _phaseEndTime = Time.time + _data.recoverTime;
            else if (Time.time >= _phaseEndTime)
                _boss.ChangeState(BossStateType.Rest);
        }

        private void SetPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
        }
    }
}
