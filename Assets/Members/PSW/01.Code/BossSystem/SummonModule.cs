using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>꼬리 끝에서 미니 촌충을 낳는다.</summary>
    public class SummonModule : MonoModule
    {
        [SerializeField] private MiniTapeworm miniPrefab;
        [Tooltip("동시에 살아 있을 수 있는 수")]
        [SerializeField, Min(1)] private int maxAlive = 4;
        [Tooltip("꼬리 뒤쪽을 기준으로 퍼져 나오는 각도")]
        [SerializeField, Range(0f, 360f)] private float spreadAngle = 120f;

        public int AliveCount => _minis.Count;

        public bool CanSummon => AliveCount < maxAlive;

        private readonly List<MiniTapeworm> _minis = new();
        private MiniTapewormPoolObject _miniPool;
        private WormMoveModule _move;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _move = owner.GetModule<WormMoveModule>();
            _miniPool = miniPrefab.GetComponent<MiniTapewormPoolObject>();
        }

        private void OnDestroy()
        {
            foreach (MiniTapeworm mini in _minis)
                if (mini != null) mini.OnDied -= HandleDied;
        }

        public void Summon(Transform target)
        {
            if (!CanSummon) return;

            IReadOnlyList<Vector2> positions = _move.Positions;
            Vector2 tail = positions[^1];
            Vector2 back = tail - positions[^2];
            float angle = Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg + Random.Range(-0.5f, 0.5f) * spreadAngle;

            MiniTapeworm mini = PoolManager.Spawn(_miniPool, tail, Quaternion.Euler(0f, 0f, angle)).Mini;
            mini.Setup(target, _move.MoveArea);
            mini.OnDied += HandleDied;
            _minis.Add(mini);
        }

        private void HandleDied(MiniTapeworm mini)
        {
            mini.OnDied -= HandleDied;
            _minis.Remove(mini);
        }
    }
}
