using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 앞에 온 플레이어를 삼켜 가뒀다가 앞으로 뱉는다. 가둔 동안 맞거나 죽으면 바로 놓아준다.
    public class EnemySnapAttackModule : EnemyBodyAttackModule
    {
        [Tooltip("입을 다물었을 때만 보이는 뚜껑")]
        [SerializeField] private SpriteRenderer lid;

        private SnapAttackDataSo _data;
        private Collider2D _body;
        private PlayerEffects _held;
        private Vector2 _lidPosition;
        private float _facing = 1f;

        private Vector2 Origin => _enemy.transform.position;

        public override bool BreaksOnHit => _held != null;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<SnapAttackDataSo>();
            _body = owner.GetComponent<Collider2D>();
            _lidPosition = lid.transform.localPosition;
            lid.enabled = false;
        }

        public override void MoveInRange(Vector2 target)
        {
            base.MoveInRange(target);
            Face(target);
        }

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            Face(target);
        }

        public override void Execute()
        {
            CanBeParried = false;
            lid.enabled = true;
            EnemySfx.Play(EnemySfx.Cue.Pop, Origin);
            if (!TryHit(out HealthModule target))
            {
                Finish();
                return;
            }

            _held = PlayerEffects.Get(target);
            float halfWidth = target.GetComponent<Collider2D>().bounds.extents.x;
            Vector2 inside = new(Origin.x + _facing * (_body.bounds.extents.x + halfWidth + 0.05f), target.transform.position.y);
            // 막 풀려난 플레이어는 가두지 않고 바로 뱉는다.
            if (!_held.Hold(this, inside, _data.holdTime)) Spit();
        }

        public override void Tick()
        {
            if (_held != null && !_held.IsHeldBy(this)) Spit();
        }

        public override void End()
        {
            base.End();
            LetGo();
        }

        protected override bool FindHitTarget(out HealthModule target)
        {
            Vector2 center = Origin + Vector2.right * (_facing * (_body.bounds.extents.x + _data.size.x * 0.5f));
            return _detection.TryGetTargetInBox(center, _data.size, 0f, out target);
        }

        private void Spit()
        {
            _held.Launch(new Vector2(_data.spitSpeed.x * _facing, _data.spitSpeed.y));
            LetGo();
            Finish();
        }

        private void LetGo()
        {
            if (_held != null) _held.Release(this);
            _held = null;
            lid.enabled = false;
        }

        private void Face(Vector2 target)
        {
            _facing = target.x < Origin.x ? -1f : 1f;
            lid.flipX = _facing < 0f;
            lid.transform.localPosition = new Vector3(_lidPosition.x * _facing, _lidPosition.y);
        }

        private void OnDisable() => LetGo();
    }
}
