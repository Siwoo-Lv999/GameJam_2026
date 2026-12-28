using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 앞쪽의 플레이어를 입으로 빨아들이고, 입에 닿으면 한 번 물고 밀어낸다.
    public class EnemySuckAttackModule : EnemyBodyAttackModule
    {
        private const float MouthDepth = 0.4f;

        [SerializeField] private SpriteRenderer area;

        private readonly List<RaycastHit2D> _walls = new();
        private SuckAttackDataSo _data;
        private Collider2D _body;
        private float _facing;
        private float _endTime;

        private Vector2 Origin => _enemy.transform.position;
        // 입은 몸 앞쪽 끝에 있고, 빨아들이는 범위도 거기서 시작한다.
        private float MouthX => _body.bounds.center.x + _facing * _body.bounds.extents.x;
        private Vector2 AreaCenter =>
            new(MouthX + _facing * _data.size.x * 0.5f, _body.bounds.min.y + _data.size.y * 0.5f);

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<SuckAttackDataSo>();
            _body = owner.GetComponent<Collider2D>();
            area.enabled = false;
        }

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            _facing = target.x < Origin.x ? -1f : 1f;
        }

        public override void Execute()
        {
            _endTime = Time.time + _data.duration;
            area.enabled = true;
            area.flipX = _facing < 0f;
            area.transform.position = AreaCenter;
            area.transform.localScale = _data.size;
        }

        public override void Tick()
        {
            if (TryHit(out HealthModule target))
                PlayerEffects.Get(target).Launch(new Vector2(_data.pushSpeed.x * _facing, _data.pushSpeed.y));
            else if (Time.time < _endTime)
                return;

            Finish();
            area.enabled = false;
        }

        public override void End()
        {
            base.End();
            area.enabled = false;
        }

        // 몸 앞에 붙은 입에 닿았는지 본다.
        protected override bool FindHitTarget(out HealthModule target)
        {
            Bounds bounds = _body.bounds;
            Vector2 mouth = new(MouthX + _facing * MouthDepth * 0.5f, bounds.center.y);
            return _detection.TryGetTargetInBox(mouth, new Vector2(MouthDepth, bounds.size.y), 0f, out target);
        }

        private void FixedUpdate()
        {
            if (!area.enabled || !_detection.TryGetTargetInBox(AreaCenter, _data.size, 0f, out HealthModule target)) return;
            if (Physics2D.Linecast(Origin, target.transform.position, _movement.SolidFilter, _walls) > 0) return;

            // 위로는 끌어올리지 않는다.
            Vector2 pull = (Origin - (Vector2)target.transform.position).normalized * _data.pullSpeed;
            pull.y = Mathf.Min(pull.y, 0f);
            PlayerEffects.Get(target).Pull(pull);
        }

        private void OnDisable() => area.enabled = false;
    }
}
