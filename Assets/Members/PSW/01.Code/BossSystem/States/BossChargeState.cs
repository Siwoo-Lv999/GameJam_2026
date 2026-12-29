using _LumenLib.FsmSystem.Runtime;
using _LumenLib.PoolingSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.States
{
    /// <summary>예고하며 조준 → 직선 돌진 → 후딜. 돌진 한 번에 한 번만 맞는다. 지나간 자리에는 불이 남는다.</summary>
    public class BossChargeState : BossState
    {
        private enum Phase { Warning, Charge, Recover }

        private readonly BossChargeStateSO _data;
        private readonly WarningModule _warning;
        private readonly AttackModule _attack;

        private Phase _phase;
        private float _phaseEndTime;
        private bool _hasHit;
        private FireTrail _fire;

        public BossChargeState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossChargeStateSO;
            Debug.Assert(_data != null, "Charge 상태에는 BossChargeStateSO를 넣어야 한다.");

            _warning = _boss.GetModule<WarningModule>();
            _attack = owner.GetComponent<AttackModule>();
        }

        public override void Enter()
        {
            _hasHit = false;
            SetPhase(Phase.Warning, _data.warningTime);
            _move.SpeedMultiplier = _data.warningSpeed;
            _move.TurnMultiplier = _data.warningTurn;
            _move.WiggleMultiplier = 0f;
            _warning.Play();
            BossSfx.Play(BossSound.TaDashPrepare);
        }

        protected override void OnUpdate()
        {
            switch (_phase)
            {
                case Phase.Warning:
                    UpdateWarning();
                    break;
                case Phase.Charge:
                    UpdateCharge();
                    break;
                case Phase.Recover:
                    if (Time.time >= _phaseEndTime)
                        _boss.ChangeState(BossStateType.Chase);
                    break;
            }
        }

        private void UpdateWarning()
        {
            if (_boss.Target != null && Time.time < _phaseEndTime - _data.aimLockTime)
                _move.SetDirection((Vector2)_boss.Target.position - _move.HeadPosition);

            if (Time.time < _phaseEndTime) return;

            _warning.Stop();
            _move.SetDirection(_move.HeadDirection);
            _move.SpeedMultiplier = _data.chargeSpeed;
            SetPhase(Phase.Charge, _data.chargeTime);
            BossSfx.Stop(BossSound.TaDashPrepare, 0.05f);
            BossSfx.Play(BossSound.TaDash);
            StartFire();
        }

        private void StartFire()
        {
            if (_data.firePrefab == null) return;

            _fire = PoolManager.Spawn(_data.firePrefab, _move.HeadPosition, Quaternion.identity);
            _fire.Ignite(_move.HeadPosition, _data.fireDamage);
        }

        private void UpdateCharge()
        {
            if (_fire != null) _fire.ExtendTo(_move.HeadPosition);

            if (!_hasHit)
                _hasHit = _attack.TryAttack(_move.HeadPosition, _data.damage, PlayHit);

            if (Time.time < _phaseEndTime) return;

            _fire = null;
            _move.SpeedMultiplier = _data.recoverSpeed;
            _move.WiggleMultiplier = 1f;
            SetPhase(Phase.Recover, _data.recoverTime);
        }

        private static void PlayHit(HealthModule target, Vector2 point) => BossSfx.PlayHit(BossSound.TaDashHit);

        private void SetPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
        }

        // 그로기나 사망으로 중간에 끊겨도 원래 상태로 돌려놓는다
        public override void Exit()
        {
            _fire = null;
            _warning.Stop();
            BossSfx.Stop(BossSound.TaDashPrepare);
            _move.SpeedMultiplier = 1f;
            _move.TurnMultiplier = 1f;
            _move.WiggleMultiplier = 1f;
        }
    }
}
