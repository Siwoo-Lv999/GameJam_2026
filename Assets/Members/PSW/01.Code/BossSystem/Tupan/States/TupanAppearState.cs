using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan.States
{
    /// <summary>녹아내리는 아메바 속에서 커지며 나온다. 다 나올 때까지는 맞지 않는다.</summary>
    public class TupanAppearState : TupanState
    {
        private readonly TupanAppearStateSO _data;
        private readonly InfectModule _infect;

        private float _startTime;
        private bool _isBorn;

        public TupanAppearState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TupanAppearStateSO;
            Debug.Assert(_data != null, "Appear 상태에는 TupanAppearStateSO를 넣어야 한다.");

            _infect = _boss.GetModule<InfectModule>();
        }

        public override void Enter()
        {
            _startTime = Time.time;
            _isBorn = false;
            _body.SetShake(_data.shake);
        }

        protected override void OnUpdate()
        {
            float time = Time.time - _startTime;

            if (!_isBorn)
            {
                float progress = Mathf.Clamp01(time / Mathf.Max(_data.meltTime, 0.01f));
                _infect.MeltCore(progress);
                _body.SetScale(Mathf.SmoothStep(0f, 1f, progress));

                if (progress >= 1f)
                {
                    _isBorn = true;
                    _infect.MoveToCorners();
                    _body.SetShake(0f);
                }
            }
            else if (time >= _data.meltTime + _data.readyTime)
                _boss.ChangeState(BossStateType.Idle);
        }

        public override void Exit()
        {
            base.Exit();
            _body.SetShake(0f);
            _body.SetHittable(true);
        }
    }
}
