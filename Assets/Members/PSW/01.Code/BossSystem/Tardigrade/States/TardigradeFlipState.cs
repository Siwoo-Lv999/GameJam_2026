using System.Collections.Generic;
using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.Modules;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade.States
{
    /// <summary>
    /// 뒤집히며 사방으로 투사체를 쏘고, 뒤집힌 동안 피해를 받는다. 잠시 버둥거리다가 서서히 부풀며 피해를 덜 받고,
    /// 마지막에 크게 부풀어 플레이어를 방 끝까지 밀어내고, 곧바로 사방으로 투사체를 쏘며 다시 일어난다.
    /// </summary>
    public class TardigradeFlipState : TardigradeState
    {
        private enum Phase { Tumble, Open, Inflate, Burst, Rise }

        // 점점 커지는 소리가 터지는 순간에 맞춰 끝나게 한다
        private const float SwellSoundTime = 2.1f;

        private readonly TardigradeFlipStateSO _data;
        private readonly ShootModule _shoot;
        private readonly List<HealthModule> _targets = new();

        private Phase _phase;
        private float _phaseEndTime;
        private bool _hasFallen;
        private bool _isSwelling;

        public TardigradeFlipState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as TardigradeFlipStateSO;
            Debug.Assert(_data != null, "Flip 상태에는 TardigradeFlipStateSO를 넣어야 한다.");

            _shoot = _boss.GetModule<ShootModule>();
        }

        public override void Enter()
        {
            SetPhase(Phase.Tumble, _data.tumbleTime);
            _hasFallen = false;
            _isSwelling = false;
            _health.Open();
            _body.Launch(new Vector2(-_body.Facing * 2f, _data.popSpeed));
            _body.Play(TardigradeClip.Tumble, _data.tumbleTime);
            _body.PlayNext(TardigradeClip.FlipIdle);
            // 바닥에 떨어질 때까지 깜빡인다
            _body.Warn(_data.shootWarningColor, float.PositiveInfinity);
        }

        public override void Exit()
        {
            base.Exit();
            BossSfx.Stop(BossSound.TdSwell);
            _health.Close();
            _stagger.Recover();
            _body.SetScale(1f);
            _body.Warn(_data.shootWarningColor, 0f);
        }

        protected override void OnUpdate()
        {
            bool isEnd = Time.time >= _phaseEndTime;

            switch (_phase)
            {
                case Phase.Tumble:
                    if (!_hasFallen && _body.IsGrounded)
                    {
                        _hasFallen = true;
                        BossSfx.Play(BossSound.TdFlip);
                        _body.Warn(_data.shootWarningColor, 0f);
                        _shoot.ShootAround(_data.shootCount, _data.shootSpeed, _data.shootDamage);
                    }
                    if (isEnd && _body.IsGrounded) SetPhase(Phase.Open, _data.openTime);
                    break;
                case Phase.Open:
                    if (isEnd) SetPhase(Phase.Inflate, _data.inflateTime);
                    break;
                case Phase.Inflate:
                    Inflate();
                    if (isEnd) Burst();
                    break;
                case Phase.Burst:
                    if (!isEnd) break;
                    _shoot.ShootAround(_data.burstShootCount, _data.burstShootSpeed, _data.burstShootDamage);
                    Rise();
                    break;
                case Phase.Rise:
                    if (isEnd) _boss.ChangeState(BossStateType.Idle);
                    break;
            }
        }

        private void Inflate()
        {
            float progress = Mathf.Clamp01(1f - (_phaseEndTime - Time.time) / _data.inflateTime);
            _health.Inflation = progress;
            if (!_isSwelling && _phaseEndTime - Time.time <= SwellSoundTime)
            {
                _isSwelling = true;
                BossSfx.Play(BossSound.TdSwell);
            }
            _body.SetScale(Mathf.Lerp(1f, _data.inflateScale, progress));
            // 터지기 직전에는 떨어서 알려 준다
            _body.SetShake(progress > 0.7f ? 0.06f : 0f);
            if (progress > 0.7f) _body.Warn(_data.warningColor, 0.1f);
        }

        private void Burst()
        {
            SetPhase(Phase.Burst, _data.burstTime);
            BossSfx.Stop(BossSound.TdSwell, 0.05f);
            BossSfx.Play(BossSound.TdRecover);
            _body.SetShake(0f);
            _body.SetScale(_data.burstScale);

            ConeArea.FindTargets(_body.Center, Vector2.right, _data.pushRadius, 360f, _body.TargetMask, _targets);
            foreach (HealthModule target in _targets)
            {
                float side = target.transform.position.x < _body.Position.x ? -1f : 1f;
                Vector2 velocity = new(_data.pushSpeed.x * side, _data.pushSpeed.y);

                if (target.TryGetComponent(out PlayerController player))
                    player.GetModule<PlayerMover>().PushToWall(velocity);
                else
                    ConeArea.Knockback(target, velocity);
            }
        }

        private void Rise()
        {
            SetPhase(Phase.Rise, _data.riseTime);
            _health.Close();
            _stagger.Recover();
            _body.SetScale(1f);
            _body.Play(TardigradeClip.Rise, _data.riseTime);
        }

        private void SetPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
        }
    }
}
