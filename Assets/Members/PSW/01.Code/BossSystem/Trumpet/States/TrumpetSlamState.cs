using Members.PSW._01.Code.CombatSystem;
using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Trumpet.States
{
    /// <summary>공처럼 움츠리며 조준 → 길게 뻗어 내려찍기 → 후딜. 한 번에 한 번만 맞는다.</summary>
    public class TrumpetSlamState : TrumpetState
    {
        private enum Phase { Warning, Strike, Recover }

        // 머리뿐 아니라 줄기에 맞아도 데미지를 준다
        private static readonly float[] HitPoints = { 0.4f, 0.7f };

        private readonly TrumpetSlamStateSO _data;
        private readonly AttackModule _attack;

        private Phase _phase;
        private float _phaseEndTime;
        private bool _hasHit;

        public TrumpetSlamState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TrumpetSlamStateSO;
            Debug.Assert(_data != null, "Slam 상태에는 TrumpetSlamStateSO를 넣어야 한다.");

            _attack = owner.GetComponent<AttackModule>();
        }

        public override void Enter()
        {
            _hasHit = false;
            SetPhase(Phase.Warning, Hurry(_data.warningTime));
            _body.Play(TrumpetClip.SlamReady);
            _body.SetStretch(_data.crouchStretch, 2.5f);
            _body.SetStraight(true);
            _body.TurnMultiplier = 2f;
            _body.SwayMultiplier = 0f;
            _warning.Play(_data.warningColor);
        }

        protected override void OnUpdate()
        {
            switch (_phase)
            {
                case Phase.Warning:
                    if (Time.time < _phaseEndTime - _data.aimLockTime)
                        AimAtTarget();
                    if (Time.time >= _phaseEndTime)
                        StartStrike();
                    break;
                case Phase.Strike:
                    if (!_hasHit)
                        TryHit();
                    if (Time.time >= _phaseEndTime && !TryCombo())
                        StartRecover();
                    break;
                case Phase.Recover:
                    if (Time.time >= _phaseEndTime)
                        _boss.ChangeState(BossStateType.Idle);
                    break;
            }
        }

        private void StartStrike()
        {
            // 플레이어가 있는 곳까지만 뻗는다
            float reach = _body.GetReach(TrumpetClip.Slam);
            float distance = _boss.Target == null
                ? reach
                : Vector2.Distance(_boss.Target.position, _body.FootPosition);

            _warning.Stop();
            _body.Play(TrumpetClip.Slam);
            BossSfx.Play(BossSound.StSlam);
            _body.SetStretch(Mathf.Clamp(distance / reach, 0.8f, _data.maxStretch), _data.strikeSpeed);
            _body.TurnMultiplier = 0f;
            SetPhase(Phase.Strike, _data.strikeTime);
        }

        private void TryHit()
        {
            _hasHit = _attack.TryAttack(_body.MouthPosition, _data.damage);

            for (int i = 0; i < HitPoints.Length && !_hasHit; i++)
                _hasHit = _attack.TryAttack(_body.GetPoint(HitPoints[i]), _data.damage);

            if (_hasHit && _boss.Target != null && _boss.Target.TryGetComponent(out HealthModule target))
            {
                float side = Mathf.Sign(_boss.Target.position.x - _body.FootPosition.x);
                ConeArea.Knockback(target, new Vector2(side, 0.7f) * _data.knockbackSpeed);
            }
        }

        private void StartRecover()
        {
            _body.Play(TrumpetClip.Idle);
            _body.SetStretch(1f, 1.5f);
            _body.SetStraight(false);
            _body.TurnMultiplier = 0.4f;
            SetPhase(Phase.Recover, _data.recoverTime);
        }

        private void SetPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
        }
    }
}
