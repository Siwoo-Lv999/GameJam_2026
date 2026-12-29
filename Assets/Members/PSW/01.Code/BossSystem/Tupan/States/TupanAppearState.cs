using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan.States
{
    /// <summary>감싸인 아메바가 풀리면서 드러나고, 이어서 꼬리와 부하들이 나온다. 다 나올 때까지는 맞지 않는다.</summary>
    public class TupanAppearState : TupanState
    {
        private readonly TupanAppearStateSO _data;
        private readonly MinionModule _minion;

        private float _startTime;
        private bool _isBorn;

        public TupanAppearState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TupanAppearStateSO;
            Debug.Assert(_data != null, "Appear 상태에는 TupanAppearStateSO를 넣어야 한다.");

            _minion = _boss.GetModule<MinionModule>();
        }

        public override void Enter()
        {
            _startTime = Time.time;
            _isBorn = false;
        }

        protected override void OnUpdate()
        {
            float time = Time.time - _startTime;

            if (!_isBorn)
            {
                float progress = Mathf.Clamp01(time / Mathf.Max(_data.meltTime, 0.01f));
                _minion.UnwrapCore(progress);

                if (progress >= 1f)
                {
                    _isBorn = true;
                    _body.SetHeadScale(1f);
                    _minion.Summon();
                }
                return;
            }

            _body.SetTailScale(Mathf.SmoothStep(0f, 1f, (time - _data.meltTime) / Mathf.Max(_data.tailTime, 0.01f)));
            if (time >= _data.meltTime + _data.readyTime)
            {
                _minion.StartChase();
                _boss.ChangeState(BossStateType.Idle);
            }
        }

        public override void Exit()
        {
            base.Exit();
            _body.SetScale(1f);
            _body.SetHittable(true);
        }
    }
}
