using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 땅속에서 멈춰 자리를 표시한 뒤 튀어나와 위에 있는 플레이어를 띄운다. 그 뒤 recovery 동안 밖에 드러나 있다.
    public class EnemyBurstAttackModule : EnemyBodyAttackModule
    {
        private const float MarkHeight = 0.49f;

        [SerializeField] private SpriteRenderer mark;

        private BurstAttackDataSo _data;
        private EnemyBurrowMovementModule _burrow;
        private float _start, _dustAt, _burstAt = -10;
        private static readonly Color Sand = new Color32(255,188,66,255);

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<BurstAttackDataSo>();
            _burrow = owner.GetModule<EnemyBurrowMovementModule>();
            mark.enabled = false;
        }

        // 사거리 안에서도 땅속에서 계속 따라간다.
        public override void MoveInRange(Vector2 target) => _movement.MoveTo(target);

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            _burrow.Burrow();
            _start = _dustAt = Time.time;
            mark.color = Color.white;
            mark.enabled = true;
            mark.transform.position = _burrow.Foot + Vector2.up * (MarkHeight * .31f);
            mark.transform.localScale = new Vector3(_data.size.x, MarkHeight, 1f);
        }

        public override void Execute()
        {
            mark.enabled = false;
            _burrow.Surface();
            _burstAt = Time.time;
            Vector2 foot = _burrow.Foot;
            EnemySfx.Play(EnemySfx.Cue.Landing, foot);
            var fx = CombatParticles.Instance;
            fx.Pulse(foot, Sand, _data.size.x);
            fx.Splash(foot, Vector2.up*1.7f, Sand, 14);
            for (int i = -3; i <= 3; i++)
            {
                float x = i/3f;
                fx.Trace(foot+Vector2.right*x*.42f,
                    new Vector2(x*.85f, _data.size.y*(1-.68f*Mathf.Abs(x))), Sand, .22f);
            }
            if (TryHit(out HealthModule target))
                PlayerEffects.Get(target).Launch(Vector2.up * _data.launchSpeed);
            Finish();
        }

        public override void End()
        {
            base.End();
            _burrow.ShakeMound(0);
            mark.enabled = false;
        }

        private void Update()
        {
            if (!mark.enabled || _burrow == null) return;
            float t = Mathf.Clamp01((Time.time-_start)/Mathf.Max(.001f,_data.windup));
            float pulse = Mathf.Abs(Mathf.Sin(t*t*12));
            _burrow.ShakeMound(t);
            mark.transform.position = _burrow.Foot + Vector2.up*(MarkHeight*.31f);
            mark.transform.localScale = new Vector3(_data.size.x,MarkHeight*(.7f+.6f*t+.24f*pulse),1);
            mark.color = Color.Lerp(Color.white,new Color(1,.33f,.12f),t*pulse);
            if (Time.time < _dustAt) return;
            _dustAt = Time.time + Mathf.Lerp(.095f,.035f,t);
            for (int side = -1; side <= 1; side += 2)
                CombatParticles.Instance.Trace(_burrow.Foot+Vector2.right*(.46f*side),
                    new Vector2(side*.44f,.24f+.62f*t),Sand,.13f);
        }

        internal void Animate(Transform body)
        {
            float age = Time.time-_burstAt;
            if (age > .46f) return;
            float lift = Mathf.Sin(Mathf.Clamp01(age/.29f)*Mathf.PI);
            float land = Mathf.Sin(Mathf.Clamp01((age-.26f)/.2f)*Mathf.PI);
            float stretch = .41f*Mathf.Exp(-age*12)-.27f*land;
            body.localScale = Vector3.Scale(body.localScale,new Vector3(1-.64f*stretch,1+stretch,1));
            body.position += Vector3.up*(lift*.64f);
            body.localRotation *= Quaternion.Euler(0,0,lift*11);
        }

        protected override bool FindHitTarget(out HealthModule target) =>
            _detection.TryGetTargetInBox(_burrow.Foot + Vector2.up * (_data.size.y * 0.5f), _data.size, 0f, out target);

        private void OnDisable()
        {
            mark.enabled = false;
            if (_burrow) _burrow.ShakeMound(0);
        }
    }
}
