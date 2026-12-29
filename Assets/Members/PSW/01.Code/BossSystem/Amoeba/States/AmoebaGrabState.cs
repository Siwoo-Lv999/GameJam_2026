using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.BossSystem.Hydra;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba.States
{
    /// <summary>가까운 아메바가 위족을 뻗어, 맞으면 들러붙어 자기 쪽으로 끌어당긴다. 빗나가면 다른 아메바가 다시 시도한다.</summary>
    public class AmoebaGrabState : AmoebaState
    {
        private readonly AmoebaGrabStateSO _data;
        private readonly GrabModule _grab;

        private AmoebaCell _lastCell;
        private HydraTentacle _tentacle;
        private int _remainCount;
        private float _endTime;

        public AmoebaGrabState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as AmoebaGrabStateSO;
            Debug.Assert(_data != null, "Grab 상태에는 AmoebaGrabStateSO를 넣어야 한다.");

            _grab = _boss.GetModule<GrabModule>();
        }

        public override void Enter()
        {
            _remainCount = _data.tryCount;
            _lastCell = null;
        }

        protected override void OnUpdate()
        {
            if (_grab.IsGrabbing || !_colony.IsAllIdle)
            {
                _endTime = Time.time + _data.recoverTime;
                return;
            }

            if (_remainCount > 0 && _boss.Target != null && _colony.AliveCount > 0)
                Shoot();
            else if (Time.time >= _endTime)
                _boss.ChangeState(BossStateType.Idle);
        }

        public override void Exit()
        {
            Unsubscribe();
            _grab.Release();
            base.Exit();
        }

        private void Shoot()
        {
            Unsubscribe();

            _lastCell = FindNearest(_boss.Target.position);
            _tentacle = _lastCell.GetTentacle(0);
            _tentacle.OnHit += HandleHit;
            _tentacle.Stab(_data.stab, _boss.Target);
            _remainCount--;
        }

        private void HandleHit(HealthModule target)
        {
            _remainCount = 0;
            _grab.Grab(_tentacle, target, _data.pullTime);
        }

        private AmoebaCell FindNearest(Vector2 point)
        {
            AmoebaCell nearest = null;
            float minDistance = float.MaxValue;

            for (int i = 0; i < _colony.PetalCount; i++)
            {
                AmoebaCell petal = _colony.GetPetal(i);
                float distance = Vector2.Distance(petal.Position, point);
                if (!petal.IsAlive || petal == _lastCell || distance >= minDistance) continue;

                nearest = petal;
                minDistance = distance;
            }

            // 혼자 남았으면 같은 아메바가 다시 뻗는다
            return nearest != null ? nearest : _lastCell;
        }

        private void Unsubscribe()
        {
            if (_tentacle != null)
                _tentacle.OnHit -= HandleHit;
            _tentacle = null;
        }
    }
}
