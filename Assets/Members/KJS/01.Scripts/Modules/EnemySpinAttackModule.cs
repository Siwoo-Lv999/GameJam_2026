using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using _LumenLib.PoolingSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemySpinAttackModule : EnemyBodyAttackModule
    {
        [SerializeField] private SpriteRenderer area;
        private SpinAttackDataSo _data;
        private SpriteRenderer _body;
        private Quaternion _rest;
        private SpriteRenderer[] _seeds;
        private readonly SpriteRenderer[] _echo = new SpriteRenderer[3];
        private float _started, _angle;
        private bool _charging, _spinning, _second;
        private static readonly Color Mint = new Color32(61, 250, 203, 255);

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<SpinAttackDataSo>();
            _body = owner.transform.Find("Visual").GetComponent<SpriteRenderer>();
            _rest = _body.transform.localRotation;
            area.enabled = false;
            _seeds = new SpriteRenderer[Mathf.Clamp(_data.shotsPerRing, 3, 12)];
            for (int i = 0; i < _seeds.Length; i++)
                _seeds[i] = MakePart("Spore", _data.orbPrefab ? _data.orbPrefab.Icon : null, 2);
            for (int i = 0; i < _echo.Length; i++)
                _echo[i] = MakePart("Spin echo", _body.sprite, -1);
        }

        private SpriteRenderer MakePart(string label, Sprite sprite, int order)
        {
            var r = new GameObject(label).AddComponent<SpriteRenderer>();
            r.transform.SetParent(area.transform.parent, false);
            r.sharedMaterial = _body.sharedMaterial;
            r.sortingLayerID = _body.sortingLayerID;
            r.sortingOrder = _body.sortingOrder + order;
            r.sprite = sprite;
            r.enabled = false;
            return r;
        }

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            Vector2 aim = target - (Vector2)_enemy.transform.position;
            _angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            _started = Time.time;
            _charging = true;
            _second = false;
            area.sprite = CombatParticles.Instance.RingSprite;
            // The drawn ring is 54 pixels wide inside a 64-pixel tile.
            float scale = _data.radius * 2f * 64f / 54f / area.transform.parent.lossyScale.x;
            area.transform.localScale = new Vector3(scale, scale, 1f);
            area.color = new Color(1,.56f,.32f,.5f);
            area.enabled = true;
        }

        public override void Execute()
        {
            _charging = false;
            _spinning = true;
            _started = Time.time;
            FireRing(0);
            Tick();
        }

        private void FireRing(int index)
        {
            if (!_data.orbPrefab) return;
            Vector2 origin = _enemy.transform.position;
            var victims = new HashSet<HealthModule>();
            for (int i = 0; i < _seeds.Length; i++)
            {
                float angle = _angle + (i + index * .5f) * 360f / _seeds.Length;
                Vector2 dir = Quaternion.Euler(0,0,angle) * Vector2.right;
                var orb = PoolManager.Spawn(_data.orbPrefab, origin, Quaternion.identity);
                orb.Launch(dir * _data.orbSpeed, _enemy.Info.damage, _data.orbLifetime,
                    victims, index == 0 ? -475 : 475);
                _seeds[i].enabled = false;
            }
            CombatParticles.Instance.Ripple(origin, _data.radius * 1.9f);
            CombatParticles.Instance.Splash(origin, Vector2.zero, Mint, 8);
        }

        public override void Tick()
        {
            float progress = (Time.time - _started) / Mathf.Max(.01f, _data.spinDuration);
            TryHit();
            if (!_second && progress >= _data.secondRingAt)
            {
                _second = true;
                FireRing(1);
            }
            if (progress >= 1)
            {
                Finish();
                ResetVisual();
            }
        }

        private void LateUpdate()
        {
            if (!_charging && !_spinning) return;
            float elapsed = Time.time - _started;
            if (_charging)
            {
                float t = Mathf.Clamp01(elapsed / Mathf.Max(.01f, _data.windup));
                _body.transform.localRotation = _rest * Quaternion.Euler(0,0,-65*t*t);
                area.color = new Color(1,.52f,.27f,.3f + t*.55f);
                Orbit(t, 0);
                return;
            }

            float p = Mathf.Clamp01(elapsed / Mathf.Max(.01f, _data.spinDuration));
            float rotation = elapsed * _data.spinSpeed - 65;
            // Ease into a whole turn so the body settles back into its original pose.
            float end = _data.spinDuration * _data.spinSpeed - 65;
            rotation += Mathf.DeltaAngle(end, 0) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.68f, 1, p));
            _body.transform.localRotation = _rest * Quaternion.Euler(0,0,rotation);
            float kick = Mathf.Exp(-12f * (p < _data.secondRingAt ? p : p - _data.secondRingAt));
            area.color = new Color(.18f,1,.81f,.5f + kick*.45f);
            if (!_second) Orbit(p / Mathf.Max(.01f, _data.secondRingAt), 1);
            for (int i = 0; i < _echo.Length; i++)
            {
                var echo = _echo[i];
                echo.enabled = true;
                echo.sprite = _body.sprite;
                echo.flipX = _body.flipX;
                echo.color = new Color(.25f,1,.84f,(3-i)*.105f);
                echo.transform.localPosition = _body.transform.localPosition;
                echo.transform.localRotation = _rest * Quaternion.Euler(0,0,rotation - 22 * (i+1));
                echo.transform.localScale = _body.transform.localScale * (1 + .11f*i + kick*.2f);
            }
        }

        private void Orbit(float t, int ring)
        {
            if (!_data.orbPrefab) return;
            float remaining = (1-t)*(1-t);
            for (int i = 0; i < _seeds.Length; i++)
            {
                float angle = _angle + (i + ring*.5f) * 360f / _seeds.Length - remaining*135;
                Quaternion q = Quaternion.Euler(0,0,angle);
                var seed = _seeds[i];
                seed.enabled = true;
                seed.transform.position = _enemy.transform.position + q * Vector3.right * (.68f + remaining*1.2f);
                seed.transform.rotation = q;
                seed.transform.localScale = Vector3.one * (.13f + t*.14f);
                seed.color = new Color(1,1,1,.35f + .55f*t);
            }
        }

        public override void End()
        {
            base.End();
            ResetVisual();
        }

        protected override bool FindHitTarget(out HealthModule target) =>
            _detection.TryGetTargetInCircle(_enemy.transform.position, _data.radius, out target);

        private void ResetVisual()
        {
            _charging = _spinning = false;
            _body.transform.localRotation = _rest;
            area.enabled = false;
            foreach (var seed in _seeds) seed.enabled = false;
            foreach (var echo in _echo) echo.enabled = false;
        }

        private void OnDisable()
        {
            if (_body && _seeds != null) ResetVisual();
        }
    }
}
