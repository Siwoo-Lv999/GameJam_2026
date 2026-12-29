using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet.States
{
    /// <summary>움츠려 떨어진 뒤 다른 자리로 헤엄쳐 가서 다시 붙는다. 헤엄치는 동안에는 무적이다. 처음 나타날 때도 이 상태로 자리를 잡는다.</summary>
    public class TrumpetMoveState : TrumpetState
    {
        private enum Phase { Detach, Swim, Attach }

        private readonly TrumpetMoveStateSO _data;

        private Phase _phase;
        private float _phaseEndTime;

        public TrumpetMoveState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TrumpetMoveStateSO;
            Debug.Assert(_data != null, "Move 상태에는 TrumpetMoveStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            SetPhase(Phase.Detach, Hurry(_data.detachTime));
            _body.Play(TrumpetClip.Move);
            _body.SetStretch(_data.swimStretch, 2.5f);
            _body.AimUp();
        }

        protected override void OnUpdate()
        {
            switch (_phase)
            {
                case Phase.Detach:
                    if (Time.time >= _phaseEndTime)
                        StartSwim();
                    break;
                case Phase.Swim:
                    if (!_body.IsSwimming)
                    {
                        SetProtected(false);
                        _body.SetStretch(1f, 3f);
                        _body.Play(TrumpetClip.Idle);
                        SetPhase(Phase.Attach, Hurry(_data.attachTime));
                    }
                    break;
                case Phase.Attach:
                    if (Time.time >= _phaseEndTime)
                        _boss.ChangeState(BossStateType.Idle);
                    break;
            }
        }

        private void StartSwim()
        {
            Vector2? target = _boss.Target != null ? _boss.Target.position : null;
            if (!_body.TrySwim(target))
                Debug.LogWarning("나팔벌레가 붙을 자리를 찾지 못해 그 자리에 머문다.", _owner);

            SetProtected(_body.IsSwimming);
            _phase = Phase.Swim;
        }

        private void SetProtected(bool isProtected)
        {
            SetInvincible(isProtected);
            _body.SetFaded(isProtected);
        }

        private void SetPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
        }
    }
}
