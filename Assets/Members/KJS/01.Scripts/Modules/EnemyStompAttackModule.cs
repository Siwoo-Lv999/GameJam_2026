using _LumenLib.ModuleSystem;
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

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<StompAttackDataSo>();
            _body = owner.GetComponent<Collider2D>();
            HideWaves();
        }

        public override void Execute()
        {
            CanBeParried = false;
            Bounds bounds = _body.bounds;
            _foot = new Vector2(bounds.center.x, bounds.min.y);
            _leftReach = GroundPath.GetReach(_foot, -1f, _data.waveReach, _data.waveSize.y, _movement.SolidFilter);
            _rightReach = GroundPath.GetReach(_foot, 1f, _data.waveReach, _data.waveSize.y, _movement.SolidFilter);
            _moved = 0f;
            _nextDust = 0;
            _enemy.Motion?.Strike(_foot);
            CombatParticles.Instance.Pulse(_foot,Dust,2.6f);
            Tick();
        }

        public override void Tick()
        {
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

        private void OnDisable() => HideWaves();
    }
}
