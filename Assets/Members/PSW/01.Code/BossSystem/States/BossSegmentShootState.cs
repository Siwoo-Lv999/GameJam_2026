using System.Collections.Generic;
using _LumenLib.FsmSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.States
{
    /// <summary>쫓아가며 예고 → 계속 움직이며 목부터 꼬리까지 마디마다 양옆으로 발사 → 후딜. 후딜 대신 바로 돌진하기도 한다.</summary>
    public class BossSegmentShootState : BossState
    {
        private enum Phase { Warning, Shoot, Recover }

        // 마디마다 소리를 내면 너무 시끄러워서 몇 마디에 한 번만 낸다
        private const int SoundStep = 3;

        private readonly BossSegmentShootStateSO _data;
        private readonly WarningModule _warning;
        private readonly ShootModule _shoot;

        private Phase _phase;
        private float _nextTime;
        private int _nextSegment;

        public BossSegmentShootState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossSegmentShootStateSO;
            Debug.Assert(_data != null, "SegmentShoot 상태에는 BossSegmentShootStateSO를 넣어야 한다.");

            _warning = _boss.GetModule<WarningModule>();
            _shoot = _boss.GetModule<ShootModule>();
        }

        public override void Enter()
        {
            _phase = Phase.Warning;
            _nextTime = Time.time + _data.warningTime;
            _nextSegment = 1; // 0번은 머리
            _move.SpeedMultiplier = _data.moveSpeed;
            _warning.Play(_data.warningColor);
        }

        protected override void OnUpdate()
        {
            ChaseTarget();

            if (Time.time < _nextTime) return;

            switch (_phase)
            {
                case Phase.Warning:
                    _warning.Stop();
                    _phase = Phase.Shoot;
                    break;
                case Phase.Shoot:
                    UpdateShoot();
                    break;
                case Phase.Recover:
                    _boss.ChangeState(BossStateType.Chase);
                    break;
            }
        }

        private void ChaseTarget()
        {
            if (_boss.Target == null) return;

            Vector2 toTarget = (Vector2)_boss.Target.position - _move.HeadPosition;
            if (toTarget.magnitude > _data.passDistance)
                _move.SetDirection(toTarget);
        }

        private void UpdateShoot()
        {
            int count = _move.Positions.Count;

            // 프레임이 느려도 발사 간격이 밀리지 않게 밀린 만큼 한 번에 쏜다
            while (_nextSegment < count && Time.time >= _nextTime)
            {
                ShootSegment(_nextSegment);
                _nextSegment++;
                _nextTime += _data.segmentInterval;
            }

            if (_nextSegment < count || TryFollowCharge(_data.chargeChance)) return;

            _phase = Phase.Recover;
            _nextTime = Time.time + _data.recoverTime;
        }

        private void ShootSegment(int index)
        {
            IReadOnlyList<Vector2> positions = _move.Positions;
            Vector2 side = Vector2.Perpendicular(positions[index - 1] - positions[index]).normalized;

            _shoot.ShootFrom(positions[index], side * _data.projectileSpeed, _data.damage);
            _shoot.ShootFrom(positions[index], -side * _data.projectileSpeed, _data.damage);

            if (index % SoundStep == 1) BossSfx.Play(BossSound.TaAcid);
        }

        // 그로기나 사망으로 중간에 끊겨도 원래 상태로 돌려놓는다
        public override void Exit()
        {
            _warning.Stop();
            _move.SpeedMultiplier = 1f;
        }
    }
}
