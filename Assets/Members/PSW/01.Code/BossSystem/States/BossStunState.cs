using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.States
{
    /// <summary>부푼 마디부터 꼬리까지 잘려 나가고, 바닥으로 떨어진 뒤 한동안 머리만 흔든다.</summary>
    public class BossStunState : BossState
    {
        // 바닥을 찾지 못해도 언젠가는 깨어난다
        private const float MaxFallTime = 3f;

        private readonly BossStunStateSO _data;
        private readonly StaggerModule _stagger;
        private readonly SegmentCutModule _cut;

        private float _endTime;
        private bool _hasLanded;

        public BossStunState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossStunStateSO;
            Debug.Assert(_data != null, "Stun 상태에는 BossStunStateSO를 넣어야 한다.");

            _stagger = _boss.GetModule<StaggerModule>();
            _cut = _boss.GetModule<SegmentCutModule>();
        }

        public override void Enter()
        {
            _cut.Cut();
            _hasLanded = false;
            _endTime = Time.time + MaxFallTime;
            _move.SetLimp(true);
        }

        protected override void OnUpdate()
        {
            if (!_hasLanded && _move.IsHeadLanded)
            {
                _hasLanded = true;
                _endTime = Time.time + _data.stunTime;
                BossSfx.Play(BossSound.TdLand);
            }

            if (Time.time >= _endTime)
                _boss.ChangeState(BossStateType.Chase);
        }

        public override void Exit()
        {
            _stagger.Recover();
            _move.SetLimp(false);
        }
    }
}
