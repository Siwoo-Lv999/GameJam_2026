using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade.States
{
    /// <summary>앞발로 앞을 휩쓴 뒤 이어서 뒷발로 뒤를 휩쓴다.</summary>
    public class TardigradeSweepState : TardigradeState
    {
        private enum Phase { FrontReady, FrontSwing, BackReady, BackSwing, Recover }

        private const int FrontPair = 3;
        private const int BackPair = 0;
        // 앞발 기준. 뒷발은 부호를 뒤집어 쓴다
        private const float ReadyAngle = -35f;
        private const float EndAngle = 115f;

        private readonly TardigradeSweepStateSO _data;

        private Phase _phase;
        private float _phaseEndTime;
        private bool _hasHit;

        public TardigradeSweepState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TardigradeSweepStateSO;
            Debug.Assert(_data != null, "Sweep 상태에는 TardigradeSweepStateSO를 넣어야 한다.");
        }

        public override void Enter()
        {
            FaceTarget();
            Ready(Phase.FrontReady, _data.frontReadyTime);
        }

        protected override void OnUpdate()
        {
            bool isEnd = Time.time >= _phaseEndTime;

            switch (_phase)
            {
                case Phase.FrontReady:
                    Pose(1f, 0f);
                    if (isEnd) Swing(Phase.FrontSwing);
                    break;
                case Phase.FrontSwing:
                    UpdateSwing(1f);
                    if (isEnd) Ready(Phase.BackReady, _data.backReadyTime);
                    break;
                case Phase.BackReady:
                    Pose(-1f, 0f);
                    if (isEnd) Swing(Phase.BackSwing);
                    break;
                case Phase.BackSwing:
                    UpdateSwing(-1f);
                    if (isEnd) Recover();
                    break;
                case Phase.Recover:
                    if (isEnd) _boss.ChangeState(BossStateType.Idle);
                    break;
            }
        }

        private void Ready(Phase phase, float duration)
        {
            SetPhase(phase, duration);
            _body.Warn(_data.warningColor, duration);
        }

        private void Swing(Phase phase)
        {
            SetPhase(phase, _data.swingTime);
            _hasHit = false;
        }

        // side가 1이면 앞, -1이면 뒤
        private void UpdateSwing(float side)
        {
            Pose(side, 1f - (_phaseEndTime - Time.time) / _data.swingTime);
            if (_hasHit) return;

            float direction = side * _body.Facing;
            Vector2 center = _body.Position + new Vector2(direction * _data.hitOffset, _data.hitSize.y * 0.5f);
            _hasHit = BoxHit.TryHit(center, _data.hitSize, _body.TargetMask, _data.damage,
                new Vector2(_data.knockback.x * direction, _data.knockback.y));
        }

        private void Pose(float side, float progress)
        {
            float angle = Mathf.Lerp(ReadyAngle, EndAngle, progress) * side;
            float stretch = progress > 0f ? _data.legStretch : 1f;
            _body.SwingLegs(side > 0f ? FrontPair : BackPair, angle, stretch);
            _body.SetTilt((progress > 0f ? 10f : -4f) * side);
        }

        private void Recover()
        {
            SetPhase(Phase.Recover, _data.recoverTime);
            _body.ResetPose();
        }

        private void SetPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
        }
    }
}
