using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using _LumenLib.PoolingSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 땅을 굴러 양쪽으로 충격파를 보낸다. 충격파가 낮아서 뛰어넘을 수 있다.
    public class EnemyStompAttackModule : EnemyBodyAttackModule
    {
        [SerializeField] private SpriteRenderer leftWave;
        [SerializeField] private SpriteRenderer rightWave;

        private StompAttackDataSo _data;
        private Collider2D _body;
        private Vector2 _foot;
        private float _leftReach;
        private float _rightReach;
        private float _moved;
        private float _step;
        private float _nextDust;
        private static readonly Color Dust = new Color32(194,151,255,255);

        private SpriteRenderer _face, _mouth, _lip;
        private float _nextShot, _lastShot, _nextSpark, _aimTime;
        private int _remaining, _total;
        private bool _chargingShot;
        internal bool IsVolley { get; private set; }
        private float Facing => _face.flipX ? -1f : 1f;
        private Vector2 Mouth => _face.transform.TransformPoint(new Vector3(6.4f*Facing,3.55f,0));
        private readonly List<RaycastHit2D> _walls = new();

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            Vector2 offset = target - (Vector2)_body.bounds.center;
            IsVolley = _face && _data.seeker && (offset.magnitude > _data.stompRange || Mathf.Abs(offset.y) > 1.9f);
            if (!IsVolley) return;
            _total = _remaining = Random.Range(3,5);
            _aimTime = Time.time;
            _lastShot = -10f;
            _chargingShot = true;
            _nextSpark = 0;
            if (!_mouth)
            {
                _mouth = AddLip("Open mouth", CombatParticles.Instance.DotSprite, new Color32(49,10,68,255),1);
                _lip = AddLip("Snout", CombatParticles.Instance.RingSprite, new Color32(255,99,183,255),2);
            }
        }

        private SpriteRenderer AddLip(string label, Sprite sprite, Color tint, int order)
        {
            var part = new GameObject(label).AddComponent<SpriteRenderer>();
            part.transform.SetParent(_enemy.transform,false);
            part.sprite = sprite;
            part.sortingLayerID = _face.sortingLayerID;
            part.sortingOrder = _face.sortingOrder + order;
            part.color = tint;
            part.enabled = false;
            return part;
        }

        private void LateUpdate()
        {
            if (!IsVolley || !_mouth) return;
            float open = _chargingShot ? Mathf.Clamp01((Time.time-_aimTime)/.5f)
                : Mathf.Clamp01(1-(Time.time-_lastShot)/.16f);
            _mouth.enabled = _lip.enabled = open > 0;
            if (open <= 0) return;
            Vector2 p = Mouth;
            _mouth.transform.position = _lip.transform.position = p;
            _mouth.transform.localScale = _lip.transform.localScale =
                new Vector3(.14f+.13f*open,.2f+.22f*open,1);
            if (_chargingShot && Time.time >= _nextSpark)
            {
                _nextSpark = Time.time + .065f;
                CombatParticles.Instance.Inhale(p,Facing);
            }
        }

        private void FireSeeker()
        {
            _chargingShot = false;
            if (!_detection.HasTarget) { Finish(); return; }
            Vector2 origin = Mouth;
            // Block a muzzle inside a wall instead of firing through it.
            if (Physics2D.Linecast(_body.bounds.center,origin,_movement.SolidFilter,_walls) > 0)
            {
                CombatParticles.Instance.Splash(_walls[0].point,Vector2.up,Dust,5);
                Finish();
                return;
            }
            float spread = (_total-_remaining)/(float)(_total-1);
            float elevation = Mathf.Lerp(62,6,spread);
            if (_detection.TargetPosition.y > origin.y+2f) elevation += 22;
            float angle = Facing > 0 ? elevation : 180f-elevation;
            var shot = PoolManager.Spawn(_data.seeker,origin,Quaternion.Euler(0,0,angle));
            shot.Launch(_detection.TargetHealth,_data,_enemy.Info.damage);
            _lastShot = Time.time;
            _nextShot = Time.time + _data.shotInterval;
            _enemy.Motion?.Spit(Facing);
            CombatParticles.Instance.Splash(origin,Vector2.right*Facing,Dust,4);
            if (--_remaining == 0) Finish();
        }

        private void HideMouth()
        {
            IsVolley = _chargingShot = false;
            if (_mouth) _mouth.enabled = false;
            if (_lip) _lip.enabled = false;
        }

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<StompAttackDataSo>();
            _body = owner.GetComponent<Collider2D>();
            _face = owner.transform.Find("Pivot/Visual")?.GetComponent<SpriteRenderer>();
            HideWaves();
        }

        public override void Execute()
        {
            CanBeParried = false;
            if (IsVolley) { FireSeeker(); return; }
            Bounds bounds = _body.bounds;
            _foot = new Vector2(bounds.center.x, bounds.min.y);
            _leftReach = GroundPath.GetReach(_foot, -1f, _data.waveReach, _data.waveSize.y, _movement.SolidFilter);
            _rightReach = GroundPath.GetReach(_foot, 1f, _data.waveReach, _data.waveSize.y, _movement.SolidFilter);
            _moved = 0f;
            _nextDust = 0;
            EnemySfx.Play(EnemySfx.Cue.Landing, _foot);
            _enemy.Motion?.Strike(_foot);
            CombatParticles.Instance.Pulse(_foot,Dust,2.6f);
            Tick();
        }

        public override void Tick()
        {
            if (IsVolley)
            {
                if (!IsFinished && Time.time >= _nextShot) FireSeeker();
                return;
            }
            _step = _data.waveSpeed * Time.deltaTime;
            _moved += _step;
            DrawWave(leftWave, -1f, _leftReach);
            DrawWave(rightWave, 1f, _rightReach);

            if (_moved >= _nextDust)
            {
                _nextDust = _moved + .46f;
                if (leftWave.enabled) CombatParticles.Instance.Trace(GetWaveCenter(-1),new Vector2(.3f,.54f),Dust,.19f);
                if (rightWave.enabled) CombatParticles.Instance.Trace(GetWaveCenter(1),new Vector2(-.3f,.54f),Dust,.19f);
            }
            if (TryHit(out HealthModule target))
                PlayerEffects.Get(target).Launch(Vector2.up * _data.popSpeed);
            if (!leftWave.enabled && !rightWave.enabled) Finish();
        }

        public override void End()
        {
            base.End();
            HideMouth();
            HideWaves();
        }

        protected override bool FindHitTarget(out HealthModule target) =>
            IsWaveHitting(leftWave, -1f, out target) || IsWaveHitting(rightWave, 1f, out target);

        // 한 프레임에 지나간 자리까지 함께 검사한다.
        private bool IsWaveHitting(SpriteRenderer wave, float direction, out HealthModule target)
        {
            target = null;
            Vector2 center = GetWaveCenter(direction) + Vector2.left * (direction * _step * 0.5f);
            Vector2 size = _data.waveSize + Vector2.right * _step;
            return wave.enabled && _detection.TryGetTargetInBox(center, size, 0f, out target);
        }

        private Vector2 GetWaveCenter(float direction) =>
            _foot + new Vector2(direction * _moved, _data.waveSize.y * 0.5f);

        private void DrawWave(SpriteRenderer wave, float direction, float reach)
        {
            bool visible = wave.enabled;
            wave.enabled = _moved + _data.waveSize.x * 0.5f <= reach;
            if (visible && !wave.enabled) CombatParticles.Instance.Splash(wave.transform.position, Vector2.up,Dust,5);
            wave.transform.position = GetWaveCenter(direction);
            wave.transform.localScale = _data.waveSize;
        }

        private void HideWaves()
        {
            leftWave.enabled = false;
            rightWave.enabled = false;
        }

        private void OnDisable()
        {
            HideMouth();
            HideWaves();
        }
    }
}
