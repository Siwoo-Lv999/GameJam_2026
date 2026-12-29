using _LumenLib.ModuleSystem;
using _LumenLib.PoolingSystem.Runtime;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.Modules;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>벽을 뚫을 때 튀는 돌과 화면 흔들림.</summary>
    public class BurrowModule : MonoModule
    {
        [SerializeField] private BossBurst debrisPrefab;
        [Tooltip("튀는 돌의 색. 하나씩 랜덤으로 고른다")]
        [SerializeField] private Color[] colors = { Color.gray };

        [Header("Rumble")]
        [Tooltip("나올 자리에서 돌이 떨어지는 간격")]
        [SerializeField] private float rumbleInterval = 0.05f;
        [SerializeField] private float rumbleWidth = 2f;
        [SerializeField] private Vector2 rumbleSpeed = new(2f, 6f);
        [SerializeField] private float rumbleShake = 0.06f;

        [Header("Break")]
        [Tooltip("벽을 뚫는 순간 튀는 돌의 수")]
        [SerializeField] private int breakCount = 22;
        [SerializeField] private Vector2 breakSpeed = new(5f, 13f);
        [SerializeField] private float breakShake = 0.3f;

        private const float RumbleShakeTime = 0.15f;
        private const float BreakShakeTime = 0.35f;
        private const float RumbleSpread = 35f;
        private const float BreakSpread = 65f;

        private Boss _boss;
        private BossBurst _debris;
        private float _nextRumbleTime;
        private float _nextShakeTime;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _boss = owner as Boss;
        }

        private void OnDestroy() => Finish();

        /// <summary>곧 뚫고 나올 자리에서 돌을 떨어뜨린다. 예고하는 동안 매 프레임 부른다.</summary>
        public void Rumble(Vector2 point, Vector2 inward)
        {
            if (Time.time >= _nextShakeTime)
            {
                _nextShakeTime = Time.time + RumbleShakeTime;
                Shake(inward, rumbleShake, RumbleShakeTime);
            }

            if (Time.time < _nextRumbleTime) return;

            _nextRumbleTime = Time.time + rumbleInterval;
            Emit(point, inward, rumbleSpeed, RumbleSpread);
        }

        /// <summary>벽이 뚫리는 순간</summary>
        public void Break(Vector2 point, Vector2 inward)
        {
            for (int i = 0; i < breakCount; i++)
                Emit(point, inward, breakSpeed, BreakSpread);

            Shake(inward, breakShake, BreakShakeTime);
            BossSfx.Play(BossSound.TdWall);
        }

        /// <summary>더 튀길 돌이 없을 때 부른다.</summary>
        public void Finish()
        {
            if (_debris != null) _debris.Finish();
            _debris = null;
        }

        private void Emit(Vector2 point, Vector2 inward, Vector2 speed, float spread)
        {
            if (_debris == null) _debris = PoolManager.Spawn(debrisPrefab, point, Quaternion.identity);

            Vector2 position = point + Vector2.Perpendicular(inward) * (Random.Range(-0.5f, 0.5f) * rumbleWidth);
            Vector2 direction = Quaternion.Euler(0f, 0f, Random.Range(-spread, spread)) * inward;
            _debris.Emit(position, direction * Random.Range(speed.x, speed.y), colors[Random.Range(0, colors.Length)]);
        }

        private void Shake(Vector2 direction, float power, float time)
        {
            if (_boss.Target != null && _boss.Target.TryGetComponent(out PlayerController player))
                player.GetModule<CameraShake>()?.Shake(direction, power, time);
        }
    }
}
