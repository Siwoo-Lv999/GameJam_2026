using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    /// <summary>모든 촉수를 사방으로 동시에 뻗는다. 촉수 사이의 빈틈에서 피한다.</summary>
    public class HydraRadialState : HydraState
    {
        private readonly HydraRadialStateSO _data;

        private int _remainCount;
        private float _angle;
        private float _endTime;

        public HydraRadialState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as HydraRadialStateSO;
            Debug.Assert(_data != null, "Radial 상태에는 HydraRadialStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _remainCount = _data.volleyCount;
            _angle = Random.Range(0f, 360f);
            _endTime = Time.time;
        }

        protected override void OnUpdate()
        {
            if (!_body.IsAllIdle)
                _endTime = Time.time + _data.recoverTime;
            else if (_remainCount > 0)
                StabAll();
            else if (Time.time >= _endTime)
                _boss.ChangeState(BossStateType.Idle);
        }

        private void StabAll()
        {
            float step = 360f / _body.TentacleCount;

            for (int i = 0; i < _body.TentacleCount; i++)
            {
                Vector2 direction = Quaternion.Euler(0f, 0f, _angle + step * i) * Vector2.right;
                HydraTentacle tentacle = _body.FindTentacle(_body.CrownPosition + direction);
                tentacle.Stab(_data.stab, _body.CrownPosition + direction * tentacle.MaxLength);
            }

            // 다음번에는 방금 비었던 사이를 찌른다
            _angle += step * 0.5f;
            _remainCount--;
        }
    }
}
