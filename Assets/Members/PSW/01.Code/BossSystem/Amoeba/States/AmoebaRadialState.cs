using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.BossSystem.Hydra;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba.States
{
    /// <summary>결합한 채로 주변 아메바들이 서로 다른 방향으로, 가운데 아메바는 플레이어에게 위족을 뻗는다.</summary>
    public class AmoebaRadialState : AmoebaState
    {
        private readonly AmoebaRadialStateSO _data;

        private int _volley;
        private float _nextTime;

        public AmoebaRadialState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as AmoebaRadialStateSO;
            Debug.Assert(_data != null, "Radial 상태에는 AmoebaRadialStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _volley = 0;
            _nextTime = Time.time;
        }

        protected override void OnUpdate()
        {
            if (!_colony.IsAllIdle)
            {
                _nextTime = Time.time + _data.recoverTime;
                return;
            }

            if (_volley < _data.volleyCount)
                Shoot();
            else if (Time.time >= _nextTime)
                _boss.ChangeState(BossStateType.Idle);
        }

        private void Shoot()
        {
            AmoebaCell first = _colony.GetPetal(0);
            float gap = 360f / (_colony.PetalCount * first.TentacleCount);
            // 한 번씩 번갈아 이전에 비어 있던 곳을 찌른다
            float shift = _volley % 2 == 0 ? 0f : gap * 0.5f;

            for (int i = 0; i < _colony.PetalCount; i++)
            {
                AmoebaCell petal = _colony.GetPetal(i);
                if (!petal.IsAlive) continue;

                for (int j = 0; j < petal.TentacleCount; j++)
                {
                    float angle = (j - (petal.TentacleCount - 1) * 0.5f) * gap + shift;
                    Vector2 direction = Quaternion.Euler(0f, 0f, angle) * _colony.GetDirection(i);
                    petal.GetTentacle(j).Stab(_data.stab, petal.Position + direction * _data.range);
                }
            }

            if (_boss.Target != null)
                _colony.Core.GetTentacle(0).Stab(_data.stab, _boss.Target);

            _volley++;
        }
    }
}
