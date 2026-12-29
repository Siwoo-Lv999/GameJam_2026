using System.Collections.Generic;
using _LumenLib.FsmSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.States
{
    /// <summary>가까운 벽으로 파고들어 사라짐 → 다른 벽에서 돌이 떨어지며 예고 → 그 벽을 뚫고 돌진 → 후딜.</summary>
    public class BossBurrowState : BossState
    {
        private enum Phase { Dive, Hidden, Warning, Charge, Recover }

        // 몸이 다 들어가지 못해도 언젠가는 다음으로 넘어간다
        private const float MaxDiveTime = 3f;
        private const float MaxPullOutTime = 0.5f;

        private static readonly Vector2[] Walls = { Vector2.left, Vector2.right, Vector2.down, Vector2.up };

        private readonly BossBurrowStateSO _data;
        private readonly WarningModule _warning;
        private readonly BurrowModule _burrow;
        private readonly AttackModule _attack;
        private readonly List<Vector2> _candidates = new();

        private Phase _phase;
        private float _phaseEndTime;
        private bool _hasBroken;
        private bool _hasHit;

        // 방 안에서 벽을 향하는 방향
        private Vector2 _diveWall;
        private Vector2 _exitWall;
        private float _exitSlant;
        private Vector2 _exitPoint;
        private Vector2 _aimPoint;

        public BossBurrowState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _data = stateData as BossBurrowStateSO;
            Debug.Assert(_data != null, "Burrow 상태에는 BossBurrowStateSO를 넣어야 한다.");

            _warning = _boss.GetModule<WarningModule>();
            _burrow = _boss.GetModule<BurrowModule>();
            _attack = owner.GetComponent<AttackModule>();
        }

        public override void Enter()
        {
            _hasHit = false;
            _hasBroken = false;
            _diveWall = FindNearestWall(_move.HeadPosition);

            SetPhase(Phase.Dive, MaxDiveTime);
            _move.SetBurrowing(true);
            _move.SetDirection(_diveWall);
            _move.SpeedMultiplier = _data.diveSpeed;
            _move.TurnMultiplier = _data.diveTurn;
            _move.WiggleMultiplier = 0f;
            _warning.Play();
        }

        protected override void OnUpdate()
        {
            // 방이 없는 씬에서는 파고들 벽이 없다
            if (!_move.HasArea)
            {
                _boss.ChangeState(BossStateType.Charge);
                return;
            }

            switch (_phase)
            {
                case Phase.Dive:
                    UpdateDive();
                    break;
                case Phase.Hidden:
                    if (Time.time >= _phaseEndTime) StartWarning();
                    break;
                case Phase.Warning:
                    UpdateWarning();
                    break;
                case Phase.Charge:
                    UpdateCharge();
                    break;
                case Phase.Recover:
                    if (Time.time >= _phaseEndTime) _boss.ChangeState(BossStateType.Chase);
                    break;
            }
        }

        private void UpdateDive()
        {
            if (!_hasBroken)
            {
                Vector2 surface = GetWallPoint(_diveWall, _move.HeadPosition);
                if (Vector2.Dot(_move.HeadPosition - surface, _diveWall) > 0f) Break(surface, -_diveWall);
            }

            if (!_move.IsAllHidden() && Time.time < _phaseEndTime) return;

            _warning.Stop();
            _move.SpeedMultiplier = 0f;
            SetPhase(Phase.Hidden, _data.hiddenTime);
        }

        private void StartWarning()
        {
            _exitWall = PickExitWall();
            _exitSlant = Random.Range(-_data.slant, _data.slant);
            SetPhase(Phase.Warning, _data.warningTime);
            Aim();
            BossSfx.Play(BossSound.TaDashPrepare);
        }

        private void UpdateWarning()
        {
            if (Time.time < _phaseEndTime - _data.aimLockTime) Aim();
            _burrow.Rumble(_exitPoint, -_exitWall);

            if (Time.time >= _phaseEndTime) StartCharge();
        }

        private void Aim()
        {
            if (_boss.Target != null) _aimPoint = _boss.Target.position;

            Vector2 side = Vector2.Perpendicular(_exitWall);
            _exitPoint = GetWallPoint(_exitWall, _aimPoint + side * (GetWallDistance(_exitWall, _aimPoint) * _exitSlant));
        }

        private void StartCharge()
        {
            Vector2 toTarget = _aimPoint - _exitPoint;
            // 벽에 딱 붙어 있어도 방 안쪽으로 나오게 한다
            Vector2 direction = Vector2.Dot(toTarget, -_exitWall) > 0.1f ? toTarget.normalized : -_exitWall;

            _hasBroken = false;
            // 머리까지 벽 속에 잠긴 자리에서 시작한다
            _move.Teleport(_exitPoint - direction * (_move.Radiuses[0] * 1.5f), direction);
            _move.SetBurrowing(false);
            _move.SpeedMultiplier = _data.chargeSpeed;
            _move.TurnMultiplier = 1f;
            SetPhase(Phase.Charge, (toTarget.magnitude + _data.overshoot) / _move.Speed);

            BossSfx.Stop(BossSound.TaDashPrepare, 0.05f);
            BossSfx.Play(BossSound.TaDash);
        }

        private void UpdateCharge()
        {
            if (!_hasBroken && Vector2.Dot(_move.HeadPosition - _exitPoint, -_exitWall) > 0f)
                Break(_exitPoint, -_exitWall);

            if (_hasBroken && !_hasHit)
                _hasHit = _attack.TryAttack(_move.HeadPosition, _data.damage, PlayHit);

            if (Time.time < _phaseEndTime) return;

            // 꼬리가 벽에 낀 채로 느려지지 않게 다 빠져나올 때까지는 계속 달린다
            if (_move.IsBuried && Time.time < _phaseEndTime + MaxPullOutTime) return;

            _move.SpeedMultiplier = _data.recoverSpeed;
            _move.WiggleMultiplier = 1f;
            SetPhase(Phase.Recover, _data.recoverTime);
        }

        private void Break(Vector2 point, Vector2 inward)
        {
            _hasBroken = true;
            _burrow.Break(point, inward);
        }

        private static void PlayHit(HealthModule target, Vector2 point) => BossSfx.PlayHit(BossSound.TaDashHit);

        private Vector2 FindNearestWall(Vector2 position)
        {
            Vector2 nearest = Walls[0];
            foreach (Vector2 wall in Walls)
                if (GetWallDistance(wall, position) < GetWallDistance(nearest, position)) nearest = wall;
            return nearest;
        }

        // 들어간 벽을 뺀 가까운 벽 중에서 고른다. 모두 멀면 반대쪽 벽으로 나온다
        private Vector2 PickExitWall()
        {
            Vector2 target = _boss.Target != null ? _boss.Target.position : _move.MoveArea.center;

            _candidates.Clear();
            foreach (Vector2 wall in Walls)
                if (wall != _diveWall && GetWallDistance(wall, target) <= _data.maxWallDistance) _candidates.Add(wall);

            return _candidates.Count > 0 ? _candidates[Random.Range(0, _candidates.Count)] : -_diveWall;
        }

        private float GetWallDistance(Vector2 wall, Vector2 position)
        {
            Rect area = _move.MoveArea;
            if (wall.x != 0f) return wall.x < 0f ? position.x - area.xMin : area.xMax - position.x;
            return wall.y < 0f ? position.y - area.yMin : area.yMax - position.y;
        }

        // position에서 가장 가까운 벽의 겉면. 방 모서리에는 몸이 끼므로 조금 떨어뜨린다
        private Vector2 GetWallPoint(Vector2 wall, Vector2 position)
        {
            Rect area = _move.MoveArea;
            float margin = _move.Radiuses[0];
            Vector2 point = Vector2.Max(area.min + Vector2.one * margin, Vector2.Min(area.max - Vector2.one * margin, position));
            return _move.FindSurface(point + wall * GetWallDistance(wall, point), -wall);
        }

        private void SetPhase(Phase phase, float duration)
        {
            _phase = phase;
            _phaseEndTime = Time.time + duration;
        }

        // 사망으로 중간에 끊겨도 원래 상태로 돌려놓는다
        public override void Exit()
        {
            _burrow.Finish();
            _warning.Stop();
            BossSfx.Stop(BossSound.TaDashPrepare);
            _move.SetBurrowing(false);
            _move.SpeedMultiplier = 1f;
            _move.TurnMultiplier = 1f;
            _move.WiggleMultiplier = 1f;
        }
    }
}
