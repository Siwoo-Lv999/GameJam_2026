using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using _LumenLib.PoolingSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    /// <summary>Start full, then replace one missing mushroom per interval.</summary>
    public class MushroomModule : MonoModule
    {
        [SerializeField] private GlowMushroom mushroomPrefab;
        [SerializeField, Min(1)] private int count = 5;
        [Tooltip("Seconds between individual mushroom spawns.")]
        [SerializeField, Min(.1f)] private float growInterval = 11f;

        [Header("Place")]
        [Tooltip("버섯끼리, 그리고 히드라와의 최소 거리")]
        [SerializeField] private float minDistance = 3.5f;
        [Tooltip("방 크기를 모를 때 히드라 양옆으로 찾는 범위")]
        [SerializeField] private Vector2 searchSize = new(12f, 10f);
        [SerializeField] private LayerMask whatIsGround;

        private const int SearchCount = 60;

        /// <summary>버섯이 하나라도 살아 있는지</summary>
        public bool HasMushroom => _mushrooms.Count > 0;
        public int AliveCount => _mushrooms.Count;
        /// <summary>한 번에 자라는 버섯 수</summary>
        public int MaxCount => count;

        private readonly List<GlowMushroom> _mushrooms = new();
        private HydraBodyModule _body;
        private HealthModule _health;
        private StaggerModule _stagger;
        private float _nextGrowTime;
        private bool _initialGrowth = true;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _body = owner.GetModule<HydraBodyModule>();
            _health = owner.GetComponent<HealthModule>();
            _stagger = owner.GetModule<StaggerModule>();
            _health.OnDead += WitherAll;
        }

        private void OnDestroy()
        {
            if (_health != null)
                _health.OnDead -= WitherAll;
            foreach (GlowMushroom mushroom in _mushrooms)
                if (mushroom != null) mushroom.OnBroken -= HandleBroken;
        }

        private void Update()
        {
            // 무너져 있는 동안 버섯이 자라 때릴 기회를 뺏지 않게 그만큼 미룬다
            if (_stagger.IsStaggered) _nextGrowTime += Time.deltaTime;

            if (!_health.IsDead && !HasMushroom && !_stagger.IsStaggered && Time.time >= _nextGrowTime)
                Grow();
        }

        private void Grow()
        {
            _nextGrowTime = Time.time + growInterval;

            Rect area = GetArea();
            // Scan the floor if random samples left gaps in a small room.
            for (int i = 0; i < SearchCount * 2; i++)
            {
                if (!TryFindGround(area, i, out Vector2 point)) continue;

                GlowMushroom mushroom = PoolManager.Spawn(mushroomPrefab, point, Quaternion.identity);
                mushroom.OnBroken += HandleBroken;
                _mushrooms.Add(mushroom);
                return;
            }
        }

        private void HandleBroken(GlowMushroom mushroom)
        {
            mushroom.OnBroken -= HandleBroken;
            // Only restart a paused timer when the first slot opens at capacity.
            if (AliveCount == count) _nextGrowTime = Time.time + growInterval;
            _mushrooms.Remove(mushroom);
            BossSfx.Play(BossSound.HyWeed);
            if (!HasMushroom) BossSfx.Play(BossSound.HyStop);
        }

        private void WitherAll()
        {
            foreach (GlowMushroom mushroom in _mushrooms)
            {
                mushroom.OnBroken -= HandleBroken;
                mushroom.Wither();
            }

            _mushrooms.Clear();
        }

        private bool TryFindGround(Rect area, int attempt, out Vector2 point)
        {
            bool scan = attempt >= SearchCount;
            float x = scan ? Mathf.Lerp(area.xMin + 1f, area.xMax - 1f, (attempt - SearchCount) / (SearchCount - 1f))
                : Random.Range(area.xMin + 1f, area.xMax - 1f);
            Vector2 origin = new(x, scan ? _body.FootPosition.y + 1f : Random.Range(area.yMin + 1f, area.yMax));
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, area.height + 1f, whatIsGround);
            point = hit.point;

            // 거리가 0이면 땅속에서 쏜 것이다. 비탈에는 심지 않는다
            if (!hit || hit.distance < 0.1f || hit.normal.y < 0.95f) return false;
            if (Vector2.Distance(point, _body.FootPosition) < minDistance) return false;

            foreach (GlowMushroom mushroom in _mushrooms)
                if (Vector2.Distance(point, mushroom.transform.position) < (scan ? minDistance * .6f : minDistance)) return false;

            return true;
        }

        private Rect GetArea()
        {
            Rect area = _body.MoveArea;
            if (area.width > 0f && area.height > 0f) return area;

            // 벽 너머에 심지 않게 벽까지만 찾는다
            float bottom = _body.FootPosition.y;
            return Rect.MinMaxRect(_body.GetSidePoint(-1f, searchSize.x).x, bottom,
                _body.GetSidePoint(1f, searchSize.x).x, bottom + searchSize.y);
        }
    }
}
