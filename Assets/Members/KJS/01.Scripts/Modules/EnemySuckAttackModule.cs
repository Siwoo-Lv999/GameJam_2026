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
        private float _endTime, _nextStream;
        private float _release = -10;
        private Color _baseTint;
        private CellRibbon _vortex;
        private static readonly Color Mint = new Color32(119,255,196,255);
        private Vector2 Mouth => new(MouthX, _body.bounds.center.y + _body.bounds.extents.y*.28f);

        private Vector2 Origin => _enemy.transform.position;
        // 입은 몸 앞쪽 끝에 있고, 빨아들이는 범위도 거기서 시작한다.
        private float MouthX => _body.bounds.center.x + _facing * _body.bounds.extents.x;
        private Vector2 AreaCenter =>
            new(MouthX + _facing * _data.size.x * 0.5f, _body.bounds.min.y + _data.size.y * 0.5f);

        public override bool BreaksOnHit => area.enabled;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<SuckAttackDataSo>();
            _body = owner.GetComponent<Collider2D>();
            _baseTint = area.color;
            _vortex = new CellRibbon(area);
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
            EnemySfx.PlayLoop(EnemySfx.Cue.Suction, Mouth, this);
            area.enabled = true;
            area.flipX = _facing < 0f;
            _nextStream = 0;
            CombatParticles.Instance.Pulse(Mouth, Mint, 1.35f);
            DrawSuction();
        }

        public override void Tick()
        {
            DrawSuction();
            if (TryHit(out HealthModule target))
                PlayerEffects.Get(target).Launch(new Vector2(_data.pushSpeed.x * _facing, _data.pushSpeed.y));
            else if (Time.time < _endTime)
                return;

            _release = Time.time;
            CombatParticles.Instance.Splash(Mouth, Vector2.right*_facing, Mint, 10);
            CombatParticles.Instance.Ripple(Mouth, 1.6f);
            Finish();
            HideSuction();
        }

        public override void End()
        {
            base.End();
            HideSuction();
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

        private void DrawSuction()
        {
            float age = Time.time - (_endTime - _data.duration);
            float pulse = Mathf.Sin(age*17);
            float reach = Mathf.SmoothStep(.22f,1,age/.11f);
            area.transform.position = AreaCenter - Vector2.right*(_facing*_data.size.x*(1-reach)*.5f);
            area.transform.localScale = new Vector3(_data.size.x*reach, _data.size.y*(1+.09f*pulse),1);
            Color tint = _baseTint;
            tint.a *= reach*(.86f+.14f*pulse)*Mathf.Clamp01((_endTime-Time.time)/.12f);
            area.color = tint;
            _vortex.Hide();
            _vortex.Draw(-age*19, 12, .045f);
            if (Time.time < _nextStream) return;
            _nextStream = Time.time + .075f;
            var fx = CombatParticles.Instance;
            fx.Inhale(Mouth,_facing);
            for (int i = 0; i < 3; i++)
            {
                float radius = (i+1.4f)*_data.size.x*.23f;
                Vector2 offset = new(_facing*radius, Mathf.Sin(age*21+i*4)*radius*.21f);
                fx.Trace(Mouth+offset, -offset*.53f, Mint, .13f+i*.022f, i==1);
            }
        }

        internal void Animate(Transform body)
        {
            float kick = Mathf.Clamp01(1-(Time.time-_release)/.25f);
            float inhale = area.enabled ? 1+.32f*Mathf.Sin((_endTime-Time.time)*17) : 0;
            float stretch = .16f*inhale - .24f*kick;
            body.localScale = Vector3.Scale(body.localScale,new Vector3(1+stretch,1-.69f*stretch,1));
            body.localRotation *= Quaternion.Euler(0,0,_facing*(12*kick-6*inhale));
        }

        private void HideSuction()
        {
            EnemySfx.StopLoop(EnemySfx.Cue.Suction, this);
            _vortex?.Hide();
            area.enabled = false;
            area.color = _baseTint;
        }

        private void OnDisable() => HideSuction();
        private void OnDestroy() => _vortex?.Dispose();
    }
}
