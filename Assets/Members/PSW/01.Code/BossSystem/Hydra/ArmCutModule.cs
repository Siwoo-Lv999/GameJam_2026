using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    /// <summary>
    /// 땅에 박힌 촉수를 베면 잘린다. 버섯이 살아 있으면 잠시 뒤 두 갈래로 다시 자라고, 버섯이 없는 동안에는 자라지 못한다.
    /// </summary>
    public class ArmCutModule : MonoModule
    {
        [Tooltip("촉수를 자르는 데 필요한 피해량. 기본 공격은 5")]
        [SerializeField, Min(1)] private int cutHealth = 10;
        [Tooltip("잘리지 않은 촉수가 이 수까지 줄면 더는 잘리지 않는다. 플레이어를 가두는 데 3개가 필요하다")]
        [SerializeField, Min(3)] private int minArms = 4;

        [Header("Regrow")]
        [Tooltip("잘린 뒤 다시 자라기까지의 시간. 버섯이 없는 동안에는 흐르지 않는다")]
        [SerializeField] private float regrowTime = 3f;
        [Tooltip("다시 자라기 전에 밑동이 꿈틀거리는 시간")]
        [SerializeField] private float warningTime = 0.8f;
        [Tooltip("촉수가 이 수까지 늘면 갈라지지 않고 하나로 자란다")]
        [SerializeField, Min(1)] private int maxArms = 10;
        [Tooltip("두 갈래가 양쪽으로 벌어지는 각도")]
        [SerializeField] private float forkAngle = 15f;
        [SerializeField] private float burstRadius = 1f;

        public int CutHealth => cutHealth;
        /// <summary>지금 더 자를 수 있는 촉수 수</summary>
        public int CuttableCount => Mathf.Max(0, _body.TentacleCount - minArms);

        private readonly Dictionary<HydraTentacle, float> _growTimes = new();
        private readonly List<HydraTentacle> _cutArms = new();
        private Boss _boss;
        private HydraBodyModule _body;
        private MushroomModule _mushroom;
        private BossBurstModule _burst;
        private HealthModule _health;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _boss = owner as Boss;
            _body = owner.GetModule<HydraBodyModule>();
            _mushroom = owner.GetModule<MushroomModule>();
            _burst = owner.GetModule<BossBurstModule>();
            _health = owner.GetComponent<HealthModule>();
            foreach (HydraTentacle arm in _body.Tentacles)
                arm.OnCut += HandleCut;
        }

        private void OnDestroy()
        {
            if (_body == null) return;

            foreach (HydraTentacle arm in _body.Tentacles)
                if (arm != null) arm.OnCut -= HandleCut;
        }

        private void HandleCut(HydraTentacle arm)
        {
            _cutArms.Add(arm);
            _growTimes[arm] = regrowTime;

            (Vector2 bottom, Vector2 top) = arm.Pillar;
            float height = _boss.Target != null ? _boss.Target.position.y : bottom.y;
            Vector2 cut = new(bottom.x, Mathf.Clamp(height, bottom.y + 0.8f, top.y - 1f));
            _burst.BurstAt(cut, burstRadius);
            _burst.BurstAt(arm.TipPosition, burstRadius * 0.7f);
            BossSfx.Play(BossSound.StSplit);

            // 위쪽은 플레이어 반대편으로 쓰러진다
            float side = _boss.Target != null && _boss.Target.position.x > cut.x ? -1f : 1f;
            CutArmPiece.Drop(arm.Line, cut, top, side, _body.FootPosition.y, transform.parent);
            CutArmPiece.Drop(arm.Line, arm.TipPosition, bottom, 0f, _body.FootPosition.y, transform.parent);
        }

        private void Update()
        {
            if (_health.IsDead || !_mushroom.HasMushroom) return;

            for (int i = _cutArms.Count - 1; i >= 0; i--)
            {
                HydraTentacle arm = _cutArms[i];
                float remain = _growTimes[arm] -= Time.deltaTime;
                if (remain <= 0f)
                {
                    _cutArms.RemoveAt(i);
                    Grow(arm);
                }
                else if (remain < warningTime)
                {
                    arm.SetWidthScale(1f + Mathf.Abs(Mathf.Sin(remain * 14f)) * 0.35f);
                }
            }
        }

        private void Grow(HydraTentacle arm)
        {
            _burst.BurstAt(arm.TipPosition, burstRadius * 0.7f);
            BossSfx.Play(BossSound.CoSplit);

            if (_body.Tentacles.Count < maxArms)
            {
                HydraTentacle twin = arm.Fork(forkAngle);
                twin.OnCut += HandleCut;
                _body.AddTentacle(twin);
                twin.Regrow();
            }

            arm.Regrow();
        }
    }
}
