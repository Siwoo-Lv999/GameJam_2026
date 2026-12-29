using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    /// <summary>두 촉수를 플레이어 양옆에 박아 길을 막고, 그동안 다른 촉수로 찌른다.</summary>
    public class HydraBlockState : HydraState
    {
        private readonly HydraBlockStateSO _data;

        private int _remainCount;
        private float _nextTime;

        public HydraBlockState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as HydraBlockStateSO;
            Debug.Assert(_data != null, "Block 상태에는 HydraBlockStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _remainCount = _data.attackCount;
            _nextTime = Time.time + _data.attackDelay;
            if (_boss.Target == null) return;

            // 양옆 바닥에 촉수를 박아 도망갈 곳을 막는다
            Vector2 center = new(_boss.Target.position.x, _body.FootPosition.y);
            StartBlock(center + Vector2.left * _data.gap);
            StartBlock(center + Vector2.right * _data.gap);
        }

        private void StartBlock(Vector2 point) => _body.FindTentacle(point)?.Stab(_data.block, point);

        protected override void OnUpdate()
        {
            if (_boss.Target == null)
            {
                _boss.ChangeState(BossStateType.Idle);
                return;
            }

            if (_remainCount > 0)
                TryAttack();
            else if (!_body.IsAllIdle)
                _nextTime = Time.time + _data.recoverTime;
            else if (Time.time >= _nextTime)
                _boss.ChangeState(BossStateType.Idle);
        }

        private void TryAttack()
        {
            if (Time.time < _nextTime) return;

            HydraTentacle tentacle = _body.FindTentacle(_boss.Target.position);
            if (tentacle == null) return;

            tentacle.Stab(_data.attack, _boss.Target);
            _remainCount--;
            _nextTime = Time.time + _data.attackInterval;
        }
    }
}
