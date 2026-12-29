using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.States
{
    /// <summary>예고하며 조준 → 산성 불을 뿜으며 추적 → 후딜. 후딜 대신 바로 돌진하기도 한다.</summary>
    public class BossBreathState : BossState
    {
        private enum Phase { Warning, Breath, Recover }

        private readonly BossBreathStateSO _data;
        private readonly WarningModule _warning;
        private readonly BreathModule _breath;

        private Phase _phase;
        private float _phaseEndTime;
        private float _nextDamageTime;

        public BossBreathState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossBreathStateSO;
            Debug.Assert(_data != null, "Breath 상태에는 BossBreathStateSO를 넣어야 한다.");

            _warning = _boss.GetModule<WarningModule>();
            _breath = _boss.GetModule<BreathModule>();
        }

        public override void Enter()
        {
            SetPhase(Phase.Warning, _data.warningTime);
            _move.SpeedMultiplier = _data.warningSpeed;
            _move.TurnMultiplier = _data.warningTurn;
            _move.WiggleMultiplier = 0f;
            _warning.Play(_data.warningColor);
        }

        protected override void OnUpdate()
        {
            switch (_phase)
            {
                case Phase.Warning:
                    LookAtTarget();
                    if (Time.time >= _phaseEndTime)
                        StartBreath();
                    break;
                case Phase.Breath:
                    ChaseTarget();
                    UpdateDamage();
                    if (Time.time >= _phaseEndTime && !TryFollowCharge(_data.chargeChance))
                        StartRecover();
                    break;
                case Phase.Recover:
                    if (Time.time >= _phaseEndTime)
                        _boss.ChangeState(BossStateType.Chase);
                    break;
            }
        }

        private void LookAtTarget()
        {
            if (_boss.Target != null)
                _move.SetDirection((Vector2)_boss.Target.position - _move.HeadPosition);
        }

        private void ChaseTarget()
        {
            LookAtTarget();

            // 바로 앞에서는 멈춰야 머리가 지나치지 않고 불이 계속 플레이어를 향한다
            float distance = _boss.Target == null
                ? 0f
                : Vector2.Distance(_boss.Target.position, _move.HeadPosition);
            _move.SpeedMultiplier = _data.breathSpeed * Mathf.InverseLerp(_data.stopDistance, _data.slowDistance, distance);
        }

        private void StartBreath()
        {
            _warning.Stop();
            _breath.Play();
            _nextDamageTime = 0f;
            _move.TurnMultiplier = _data.breathTurn;
            SetPhase(Phase.Breath, _data.breathTime);
        }

        private void UpdateDamage()
        {
            if (Time.time >= _nextDamageTime && _breath.TryAttack(_data.damage))
                _nextDamageTime = Time.time + _data.damageInterval;
        }

        private void StartRecover()
        {
            _breath.Stop();
            _move.SpeedMultiplier = _data.recoverSpeed;
            _move.TurnMultiplier = 1f;
            _move.WiggleMultiplier = 1f;
            SetPhase(Phase.Recover, _data.recoverTime);
        }

        private void SetPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
        }

        // 그로기나 사망으로 중간에 끊겨도 원래 상태로 돌려놓는다
        public override void Exit()
        {
            _warning.Stop();
            _breath.Stop();
            _move.SpeedMultiplier = 1f;
            _move.TurnMultiplier = 1f;
            _move.WiggleMultiplier = 1f;
        }
    }
}
