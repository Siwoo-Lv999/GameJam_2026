using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 섬모를 돌려 예고한 뒤, 앞쪽 넓은 범위에 물살을 일으켜 피해를 주고 밀어낸다.
    public class EnemyCurrentAttackModule : EnemyBodyAttackModule
    {
        private const float CiliaSpinSpeed = 720f;

        [SerializeField] private Transform cilia;
        [SerializeField] private SpriteRenderer area;

        private readonly List<RaycastHit2D> _walls = new();
        private CurrentAttackDataSo _data;
        private SpriteRenderer _visual;
        private Vector3 _ciliaPosition;
        private float _facing;
        private float _endTime;
        private bool _isSpinning;

        private Vector2 Origin => _enemy.transform.position;
        private Vector2 Center => Origin + Vector2.right * (_facing * _data.size.x * 0.5f);

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<CurrentAttackDataSo>();
            area.enabled = false;
            _visual = owner.GetComponentInChildren<SpriteRenderer>();
            _ciliaPosition = cilia.localPosition;
        }

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            _facing = target.x < Origin.x ? -1f : 1f;
            _isSpinning = true;
        }

        public override void Execute()
        {
            _endTime = Time.time + _data.duration;
            area.enabled = true;
            area.transform.position = Center;
            area.transform.localScale = new Vector3(_data.size.x, _data.size.y, 1f) / area.transform.parent.lossyScale.x;
            Tick();
        }

        public override void Tick()
        {
            if (TryHit(out HealthModule target) && target.TryGetComponent(out Rigidbody2D body))
                body.linearVelocity = new Vector2(_facing * _data.knockback, _data.knockback * 0.3f);

            if (Time.time < _endTime) return;
            Finish();
            ResetVisual();
        }

        public override void End()
        {
            base.End();
            ResetVisual();
        }

        // 벽 뒤에 있으면 물살이 닿지 않는다.
        protected override bool FindHitTarget(out HealthModule target) =>
            _detection.TryGetTargetInBox(Center, _data.size, 0f, out target) &&
            Physics2D.Linecast(Origin, target.transform.position, _movement.SolidFilter, _walls) == 0;

        private void Update()
        {
            if (_visual == null) return;

            // 그림이 뒤집히면 섬모도 같은 쪽으로 옮긴다.
            float side = _visual.flipX ? -1f : 1f;
            cilia.localPosition = new Vector3(_ciliaPosition.x * side, _ciliaPosition.y, _ciliaPosition.z);
            if (_isSpinning) cilia.Rotate(0f, 0f, CiliaSpinSpeed * Time.deltaTime);
        }

        private void ResetVisual()
        {
            _isSpinning = false;
            cilia.localRotation = Quaternion.identity;
            area.enabled = false;
        }
    }
}
