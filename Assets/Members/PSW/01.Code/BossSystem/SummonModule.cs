using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>머리를 뺀 마디 중 아무 데서나 미니 촌충을 낳는다.</summary>
    public class SummonModule : MonoModule
    {
        [SerializeField] private MiniTapeworm miniPrefab;
        [Tooltip("동시에 살아 있을 수 있는 수")]
        [SerializeField, Min(1)] private int maxAlive = 5;
        [Tooltip("마디 옆쪽을 기준으로 퍼져 나오는 각도")]
        [SerializeField, Range(0f, 360f)] private float spreadAngle = 120f;

        public int AliveCount => _minis.Count;

        public bool CanSummon => AliveCount < maxAlive;

        private readonly List<MiniTapeworm> _minis = new();
        private MiniTapewormPoolObject _miniPool;
        private WormMoveModule _move;
        private int _lastIndex;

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
            int index = PickSegment(positions.Count);
            Vector2 forward = positions[index - 1] - positions[index];
            Vector2 side = Vector2.Perpendicular(forward) * (Random.value < 0.5f ? 1f : -1f);
            float angle = Mathf.Atan2(side.y, side.x) * Mathf.Rad2Deg + Random.Range(-0.5f, 0.5f) * spreadAngle;

            MiniTapeworm mini = PoolManager.Spawn(_miniPool, positions[index], Quaternion.Euler(0f, 0f, angle)).Mini;
            mini.Setup(target, _move.MoveArea);
            mini.OnDied += HandleDied;
            _minis.Add(mini);
            BossSfx.Play(BossSound.TaSpawn);
        }

        // 0번은 머리라서 빼고, 같은 마디에서 연달아 나오지 않게 한다
        private int PickSegment(int count)
        {
            int index = Random.Range(1, count);
            if (index == _lastIndex)
                index = index % (count - 1) + 1;

            _lastIndex = index;
            return index;
        }

        private void HandleDied(MiniTapeworm mini)
        {
            mini.OnDied -= HandleDied;
            _minis.Remove(mini);
        }
    }
}
