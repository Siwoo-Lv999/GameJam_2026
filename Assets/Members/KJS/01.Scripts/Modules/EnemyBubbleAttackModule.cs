using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    public class EnemyBubbleAttackModule : EnemyAttackModule
    {
        private readonly List<EnemyBubble> _bubbles = new();
        private BubbleAttackDataSo _data;
        private Vector2 _target;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _data = GetData<BubbleAttackDataSo>();
        }

        public override void MoveInRange(Vector2 target) => _movement.KeepDistance(target, _data.keepDistance);

        public override void Begin(Vector2 target)
        {
            base.Begin(target);
            _target = target;
        }

        public override void Execute()
        {
            _bubbles.RemoveAll(bubble => bubble == null);
            if (_bubbles.Count >= _data.maxBubbles)
            {
                Destroy(_bubbles[0].gameObject);
                _bubbles.RemoveAt(0);
            }

            Vector2 position = _enemy.transform.position;
            float side = _target.x < position.x ? -1f : 1f;
            EnemyBubble bubble = Instantiate(_data.bubblePrefab, position, Quaternion.identity);
            bubble.Release(new Vector2(_data.bubbleSpeed.x * side, _data.bubbleSpeed.y), _data.liftSpeed, _data.bubbleLifetime);
            _bubbles.Add(bubble);
            _enemy.Motion?.Fire(new Vector2(side, .45f).normalized);
        }
    }
}
