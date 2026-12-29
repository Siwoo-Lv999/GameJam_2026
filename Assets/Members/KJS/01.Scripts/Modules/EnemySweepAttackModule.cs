using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 플레이어 쪽에서 시작해 반대쪽까지 촉수를 휘두른다. 맞은 플레이어는 잠시 그 자리에 붙잡힌다.
    public class EnemySweepAttackModule : EnemyBodyAttackModule
    {
        private const float AimLineWidth = 0.06f;
        private const float MaxAngleStep = 4f;

        [SerializeField] private SpriteRenderer tentacle;

        private readonly List<RaycastHit2D> _walls = new();
        private SweepAttackDataSo _data;
        private float _angle;
        private float _side;

        private Vector2 Origin => _enemy.transform.position;
        private Vector2 Direction => Quaternion.Euler(0f, 0f, _angle) * _enemy.transform.up;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<SweepAttackDataSo>();
            tentacle.enabled = false;
        }

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            _side = Vector2.Dot(target - Origin, _enemy.transform.right) < 0f ? 1f : -1f;
            _angle = _side * _data.arc * 0.5f;
            Draw(AimLineWidth);
        }

        public override void Execute()
        {
            EnemySfx.Play(EnemySfx.Cue.Whip, Origin);
            Tick();
        }

        // 프레임이 길어도 플레이어를 건너뛰지 않도록 조금씩 나눠 돌린다.
        public override void Tick()
        {
            float left = _data.arc / _data.sweepTime * Time.deltaTime;
            while (left > 0f && _angle * _side > -_data.arc * 0.5f)
            {
                float step = Mathf.Min(left, MaxAngleStep);
                left -= step;
                _angle -= _side * step;
                if (TryHit(out HealthModule target))
                    PlayerEffects.Get(target).Hold(this, target.transform.position, _data.holdTime);
            }

            Draw(_data.width);
            if (_angle * _side > -_data.arc * 0.5f) return;
            Finish();
            tentacle.enabled = false;
        }

        public override void End()
        {
            base.End();
            tentacle.enabled = false;
        }

        protected override bool FindHitTarget(out HealthModule target)
        {
            float reach = GetReach();
            return _detection.TryGetTargetInBox(Origin + Direction * (reach * 0.5f), new Vector2(_data.width, reach),
                Vector2.SignedAngle(Vector2.up, Direction), out target);
        }

        private float GetReach()
        {
            float radius = _data.width * 0.5f;
            int count = Physics2D.CircleCast(Origin, radius, Direction, _movement.SolidFilter, _walls, _data.reach - radius);
            return count > 0 ? _walls[0].distance + radius : _data.reach;
        }

        private void Draw(float width)
        {
            float reach = GetReach();
            tentacle.enabled = true;
            tentacle.transform.position = Origin + Direction * (reach * 0.5f);
            tentacle.transform.up = Direction;
            tentacle.flipX = _side < 0f;
            tentacle.color = width == AimLineWidth ? new Color(1, 1, 1, .65f) : Color.white;
            tentacle.transform.localScale = new Vector3(width, reach, 1f);
        }

        private void OnDisable() => tentacle.enabled = false;
    }
}
