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
        private const float DropTravelTime = 0.35f;

        [SerializeField] private Transform cilia;
        [SerializeField] private SpriteRenderer area;
        [SerializeField] private SpriteRenderer[] drops;

        private readonly List<RaycastHit2D> _walls = new();
        private CurrentAttackDataSo _data;
        private SpriteRenderer _visual;
        private Vector3 _ciliaPosition;
        private float _facing;
        private float _endTime;
        private bool _isSpinning;
        private CellRibbon _water;
        private Color _waterColor;
        private float _releaseAt, _spinStart;
        private const float Spread = .17f, Fade = .22f;

        private Vector2 Origin => _enemy.transform.position;
        private Vector2 Center => Origin + Vector2.right * (_facing * _data.size.x * 0.5f);

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<CurrentAttackDataSo>();
            area.enabled = false;
            _waterColor = area.color;
            _water = new CellRibbon(area);
            _visual = owner.GetComponentInChildren<SpriteRenderer>();
            _ciliaPosition = cilia.localPosition;
        }

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            _facing = target.x < Origin.x ? -1f : 1f;
            _isSpinning = true;
            _spinStart = Time.time;
            _releaseAt = _spinStart + _data.windup;
            _endTime = _releaseAt + _data.duration;
            area.flipX = _facing < 0f;
        }

        public override void Execute()
        {
            EnemySfx.PlayLoop(EnemySfx.Cue.Water, Origin, this);
            _releaseAt = Time.time;
            _endTime = _releaseAt + _data.duration;
            Tick();
        }

        public override void Tick()
        {
            if (TryHit(out HealthModule target) && target.TryGetComponent(out Rigidbody2D body))
                body.linearVelocity = new Vector2(_facing * _data.knockback, _data.knockback * 0.3f);

            MoveDrops();
            if (Time.time < _endTime) return;
            Finish();
            EnemySfx.StopLoop(EnemySfx.Cue.Water, this);
            foreach (var drop in drops) drop.enabled = false;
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
            if (!_isSpinning) return;
            float tail = Mathf.Clamp01((Time.time-_endTime)/Fade);
            if (tail >= 1) { ResetVisual(); return; }
            float angle = CiliaSpinSpeed * (Mathf.Min(Time.time,_endTime)-_spinStart);
            // Coast forward to a whole turn instead of snapping back to zero.
            float rest = Mathf.Ceil(angle/360f)*360f;
            cilia.localRotation = Quaternion.Euler(0,0,Mathf.Lerp(angle,rest,tail*(2-tail)));
        }

        private void LateUpdate()
        {
            if (!_isSpinning) return;
            float age = Time.time - _releaseAt;
            float rise = Mathf.SmoothStep(0,1,1 + age/Spread);
            if (rise <= 0) return;
            float tail = Mathf.SmoothStep(0,1,(Time.time-_endTime)/Fade);
            // Anchor the leading swell at the mouth, then let the trailing edge drift away.
            float length = rise * (1-.34f*tail);
            float center = .5f*length + .44f*tail;
            area.enabled = true;
            area.transform.position = Origin + Vector2.right * (_facing*_data.size.x*center);
            float height = (.32f+.68f*rise)*(1-.47f*tail)*(1+.055f*Mathf.Sin(age*19));
            area.transform.localScale = new Vector3(_data.size.x*length, _data.size.y*height, 1f)
                / area.transform.parent.lossyScale.x;
            Color tint = _waterColor;
            tint.a *= rise*(1-tail);
            area.color = tint;
            _water.Hide();
            _water.Draw(age*15, 10, .055f*rise);
        }

        private void OnDestroy() => _water?.Dispose();

        private void OnDisable() => ResetVisual();

        // 물방울은 겉모습이라 판정과 상관없다. 몸 쪽에서 차례로 나와 판정 범위 끝까지 흐른다.
        private void MoveDrops()
        {
            float elapsed = Time.time - (_endTime - _data.duration);
            for (int i = 0; i < drops.Length; i++)
            {
                SpriteRenderer drop = drops[i];
                float flow = elapsed / DropTravelTime - (float)i / drops.Length;
                drop.enabled = flow >= 0f;
                if (!drop.enabled) continue;

                float progress = Mathf.Repeat(flow, 1f);
                float row = i * 3 % drops.Length / (drops.Length - 1f) * 2f - 1f;
                Vector2 half = _data.size * 0.5f - (Vector2)drop.bounds.extents;
                float x = Mathf.Lerp(-half.x, half.x, progress) * _facing;
                float y = row * half.y * Mathf.Min(1f, progress * 3f);
                drop.transform.position = Center + new Vector2(x, y);
                drop.flipX = _facing < 0f;
            }
        }

        private void ResetVisual()
        {
            _isSpinning = false;
            EnemySfx.StopLoop(EnemySfx.Cue.Water, this);
            _water?.Hide();
            area.color = _waterColor;
            cilia.localRotation = Quaternion.identity;
            area.enabled = false;
            foreach (SpriteRenderer drop in drops) drop.enabled = false;
        }
    }
}
