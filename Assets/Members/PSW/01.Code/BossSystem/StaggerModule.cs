using System;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>
    /// 보스를 무너뜨린다. 여러 번 맞거나, 약점이 드러난 동안 갈고리에 뚫리면 무너지는 상태로 바꾼다.
    /// 무너지는 상태는 일어날 때 Recover를 불러야 한다.
    /// </summary>
    public class StaggerModule : MonoModule, IBodyMark
    {
        [Tooltip("무너지면 바뀔 상태")]
        [SerializeField] private BossStateType staggerState = BossStateType.Flip;
        [Tooltip("이만큼 맞으면 무너진다. 0이면 맞아서는 무너지지 않는다")]
        [SerializeField, Min(0)] private int hitsToStagger = 16;

        [Header("Weak point")]
        [Tooltip("약점이 드러난 동안 몸 위에 뜨는 표시")]
        [SerializeField] private SpriteRenderer weakMark;
        [Tooltip("갈고리가 표시에서 이 거리 안을 지나야 뚫린다. 0이면 몸 어디를 뚫어도 된다")]
        [SerializeField, Min(0f)] private float weakRadius;
        [Tooltip("약점이 드러날 때 나는 소리")]
        [SerializeField] private BossSound exposeSound = BossSound.TdVulnerable;
        [Tooltip("표시가 1초에 도는 각도")]
        [SerializeField] private float markSpin = 120f;
        [Tooltip("표시가 커졌다 작아지는 정도")]
        [SerializeField, Range(0f, 0.5f)] private float markPulse = 0.12f;

        private const float PulseSpeed = 14f;

        /// <summary>맞거나 다시 일어났을 때. 무너지기까지 얼마나 찼는지를 0~1로 넘긴다</summary>
        public event Action<float> OnChanged;

        public Renderer Mark => weakMark;
        public bool IsStaggered { get; private set; }
        /// <summary>켜면 맞거나 뚫려도 무너지지 않는다. 도중에 끊기면 안 되는 상태로 넘어갈 때 쓴다</summary>
        public bool IsBlocked { get; set; }
        /// <summary>갈고리로 뚫으면 바로 무너지는지</summary>
        public bool IsExposed { get; private set; }

        private Boss _boss;
        private HealthModule _health;
        private int _hitCount;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _boss = owner as Boss;
            _health = owner.GetComponent<HealthModule>();
            _health.OnDamage += AddHit;
            weakMark.enabled = false;
        }

        private void OnDestroy()
        {
            if (_health != null)
                _health.OnDamage -= AddHit;
        }

        /// <summary>한 대 맞은 것으로 센다. 피해를 받으면 저절로 불리고, 피해 없이 막았을 때만 직접 부른다.</summary>
        public void AddHit()
        {
            if (hitsToStagger == 0 || IsBlocked || IsStaggered || _health.Health <= 0) return;

            _hitCount++;
            OnChanged?.Invoke(Mathf.Clamp01((float)_hitCount / hitsToStagger));

            if (_hitCount >= hitsToStagger)
                Stagger();
        }

        /// <summary>약점을 드러내거나 감춘다.</summary>
        public void SetExposed(bool isExposed)
        {
            if (isExposed && !IsExposed) BossSfx.Play(exposeSound);

            IsExposed = isExposed;
            weakMark.enabled = isExposed;
        }

        /// <summary>표시를 옮긴다. 약점이 몸의 한 곳일 때 쓴다.</summary>
        public void MoveMark(Vector2 position) => weakMark.transform.position = position;

        /// <summary>갈고리가 start에서 hook에 꽂혀 end까지 뚫고 갈 때 부른다. 약점을 지나서 무너졌으면 true.</summary>
        public bool TryPierce(Vector2 start, Vector2 hook, Vector2 end)
        {
            if (!IsExposed || IsBlocked || IsStaggered || _health.IsDead) return false;
            if (weakRadius > 0f && !IsNearMark(start, hook) && !IsNearMark(hook, end)) return false;

            Stagger();
            return true;
        }

        private bool IsNearMark(Vector2 start, Vector2 end)
        {
            Vector2 mark = weakMark.transform.position;
            Vector2 path = end - start;
            float progress = path.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(mark - start, path) / path.sqrMagnitude) : 0f;
            return Vector2.Distance(mark, start + path * progress) <= weakRadius;
        }

        /// <summary>다시 일어나서 처음부터 센다.</summary>
        public void Recover()
        {
            IsStaggered = false;
            _hitCount = 0;
            OnChanged?.Invoke(0f);
        }

        private void Stagger()
        {
            IsStaggered = true;
            SetExposed(false);
            _boss.ChangeState(staggerState);
        }

        private void Update()
        {
            if (!IsExposed) return;

            Transform mark = weakMark.transform;
            mark.Rotate(0f, 0f, markSpin * Time.deltaTime);
            mark.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * PulseSpeed) * markPulse);
        }
    }
}
