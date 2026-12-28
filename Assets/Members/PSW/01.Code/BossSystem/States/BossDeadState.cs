using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.States
{
    /// <summary>그 자리에 멈춘 뒤 꼬리부터 한 마디씩 사라진다. 이미 낳은 미니 촌충은 남는다.</summary>
    public class BossDeadState : BossState
    {
        private readonly BossDeadStateSO _data;

        private float _vanishStartTime;
        private int _remainCount;

        public BossDeadState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossDeadStateSO;
            Debug.Assert(_data != null, "Dead 상태에는 BossDeadStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            _move.enabled = false;
            _remainCount = _move.Bodies.Count;
            _vanishStartTime = Time.time + _data.stopTime;
        }

        protected override void OnUpdate()
        {
            float progress = Mathf.Clamp01((Time.time - _vanishStartTime) / Mathf.Max(_data.vanishTime, 0.01f));
            int remain = Mathf.CeilToInt(_move.Bodies.Count * (1f - progress));

            while (_remainCount > remain)
                _move.Bodies[--_remainCount].gameObject.SetActive(false);

            if (_remainCount == 0)
                Object.Destroy(_owner);
        }
    }
}
