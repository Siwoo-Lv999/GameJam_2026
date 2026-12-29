using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 주변 땅에 끈끈한 그물을 펼친다. 안에 있는 플레이어는 느려지고 일정 간격으로 피해를 받는다.
    public class EnemyNetAttackModule : EnemyAttackModule
    {
        [SerializeField] private SpriteRenderer net;

        private NetAttackDataSo _data;
        private Collider2D _body;
        private Vector2 _center;
        private Vector2 _size;
        private float _endTime;
        private float _damageTime;
        private Color _baseTint;
        private float _nextBead;
        private static readonly Color Amber = new Color32(255,189,86,255);

        public override bool IsFinished => !net.enabled;
        public override bool BreaksOnHit => net.enabled;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<NetAttackDataSo>();
            _body = owner.GetComponent<Collider2D>();
            _baseTint = net.color;
            net.enabled = false;
        }

        public override void Execute()
        {
            Bounds bounds = _body.bounds;
            Vector2 foot = new(bounds.center.x, bounds.min.y);
            float left = GroundPath.GetReach(foot, -1f, _data.reach, _data.height, _movement.SolidFilter);
            float right = GroundPath.GetReach(foot, 1f, _data.reach, _data.height, _movement.SolidFilter);

            _center = foot + new Vector2((right - left) * 0.5f, _data.height * 0.5f);
            _size = new Vector2(left + right, _data.height);
            _endTime = Time.time + _data.duration;
            _damageTime = Time.time + _data.damageInterval;

            net.enabled = true;
            net.transform.position = _center;
            net.transform.localScale = _size;
            _nextBead = Time.time;
            EnemySfx.Play(EnemySfx.Cue.Landing, foot);
            _enemy.Motion?.Strike(foot);
            CombatParticles.Instance.Pulse(foot, Amber, 1.7f);
        }

        public override void Tick()
        {
            if (Time.time >= _endTime)
            {
                net.enabled = false;
                return;
            }

            float remaining = _endTime - Time.time;
            float beat = .5f + .5f*Mathf.Cos(remaining * (remaining < .6f ? 32 : 9));
            net.color = Color.Lerp(_baseTint, Color.white, beat*.34f);
            if (Time.time >= _nextBead)
            {
                _nextBead = Time.time + .105f;
                float offset = Mathf.PingPong((_data.duration-remaining)*1.9f,1)*_size.x*.48f;
                for (int i=-1; i<=1; i+=2)
                    CombatParticles.Instance.Trace(_center+Vector2.right*(offset*i),Vector2.up*.35f,Amber,.105f,true);
            }
            if (Time.time < _damageTime || !TryFindTarget(out HealthModule target)) return;
            _damageTime = Time.time + _data.damageInterval;
            CombatParticles.Instance.Pulse(new Vector2(target.transform.position.x,_center.y),Amber,.78f);
            target.CastDamage(_enemy.Info.damage);
        }

        public override void End()
        {
            base.End();
            net.enabled = false;
        }

        private bool TryFindTarget(out HealthModule target) =>
            _detection.TryGetTargetInBox(_center, _size, 0f, out target);

        private void FixedUpdate()
        {
            if (net.enabled && TryFindTarget(out HealthModule target))
                PlayerEffects.Get(target).Slow(_data.moveRate, _data.jumpRate);
        }

        private void OnDisable() => net.enabled = false;
    }
}
