using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra.States
{
    /// <summary>A radial volley leads into a diagonal cut and a low-health tide.</summary>
    public class HydraRadialState : HydraState
    {
        private readonly HydraRadialStateSO _data;

        private int _remaining;
        private float _angle;
        private float _endTime;
        private bool _cut, _tide, _isTideOn;

        public HydraRadialState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as HydraRadialStateSO;
            Debug.Assert(_data != null, "Radial 상태에는 HydraRadialStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _remaining = _data.volleyCount;
            _angle = Random.Range(0f, 360f);
            _cut = _tide = _isTideOn = false;
            _endTime = Time.time;
        }

        protected override void OnUpdate()
        {
            if (!_boss.Target)
            {
                _boss.ChangeState(BossStateType.Idle);
                return;
            }

            var arena = _body.Arena;
            // 모든 촉수가 바닥을 쓰느라 입이 비어 있다
            SetExposed(_isTideOn && arena.Busy);
            if (arena.Busy)
            {
                _endTime = Time.time + _data.recoverTime;
                return;
            }
            if (_remaining > 0) StabAll();
            else if (!_cut)
            {
                _cut = true;
                _tide = arena.Critical;
                arena.Cut(_boss.Target.position, _data.cutWarning, _data.stab.damage, arena.Enraged);
            }
            else if (_tide)
            {
                _tide = false;
                _isTideOn = true;
                arena.Tide(_boss.Target, _data.tideWarning, _data.stab.damage);
            }
            else if (Time.time >= _endTime) _boss.ChangeState(BossStateType.Idle);
        }
        private void StabAll()
        {
            int count = _body.TentacleCount;
            float step = 360f / count;

            for (int i = 0; i < count; i++)
            {
                Vector2 direction = Quaternion.Euler(0f, 0f, _angle + step * i) * Vector2.right;
                HydraTentacle tentacle = _body.FindTentacle(_body.CrownPosition + direction);
                tentacle.Stab(_data.stab, _body.CrownPosition + direction * tentacle.MaxLength);
            }

            // 다음번에는 방금 비었던 사이를 찌른다
            _angle += step * 0.5f;
            _remaining--;
        }
    }
}
