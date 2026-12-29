using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba.States
{
    /// <summary>떠다니며 기다리다가 다음 공격을 고른다. 결합 → 다중 촉수 → 분리 → 돌진 → 교대 촉수와 흡착 → 돌진 → 재결합을 되풀이한다.</summary>
    public class AmoebaIdleState : AmoebaState
    {
        private readonly AmoebaIdleStateSO _data;

        private float _endTime;
        private int _attackCount;
        private bool _isGrabNext;
        private bool _hasRushedAgain;

        public AmoebaIdleState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as AmoebaIdleStateSO;
            Debug.Assert(_data != null, "Idle 상태에는 AmoebaIdleStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _endTime = Time.time + Random.Range(_data.idleTime.x, _data.idleTime.y);
            _colony.IsDrifting = true;
        }

        protected override void OnUpdate()
        {
            if (_boss.Target == null || Time.time < _endTime) return;

            _boss.ChangeState(PickNext());
        }

        public override void Exit()
        {
            base.Exit();
            _colony.IsDrifting = false;
        }

        private BossStateType PickNext()
        {
            int maxCount = _colony.IsJoined ? _data.joinedAttackCount : _data.splitAttackCount;
            if (_attackCount >= maxCount)
            {
                // 다시 모이기 전에 한 번 더 돌진한다
                if (!_colony.IsJoined && !_hasRushedAgain)
                {
                    _hasRushedAgain = true;
                    return BossStateType.Rush;
                }

                _hasRushedAgain = false;
                _attackCount = 0;
                return _colony.IsJoined ? BossStateType.Split : BossStateType.Join;
            }

            _attackCount++;
            if (_colony.IsJoined) return BossStateType.Radial;

            _isGrabNext = !_isGrabNext;
            return _isGrabNext ? BossStateType.Grab : BossStateType.Stab;
        }
    }
}
