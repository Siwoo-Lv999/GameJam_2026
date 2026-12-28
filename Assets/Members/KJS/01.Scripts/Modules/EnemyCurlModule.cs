using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 공격 준비 동안 Visual만 움츠렸다가 공격이 시작되거나 끊기면 되돌린다.
    public class EnemyCurlModule : MonoModule
    {
        [SerializeField] private Vector2 curlScale = new(0.5f, 0.8f);
        [SerializeField] private float curlTime = 0.15f;
        [Tooltip("비우면 Visual을 움츠린다.")]
        [SerializeField] private Transform target;

        private Enemy _enemy;
        private Transform _visual;
        private Vector3 _originalScale;
        private float _startTime;
        private bool _wasAttacking;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _enemy = (Enemy)owner;
            _visual = target != null ? target : owner.GetComponentInChildren<SpriteRenderer>().transform;
            _originalScale = _visual.localScale;
        }

        private void Update()
        {
            if (_enemy == null) return;

            bool isAttacking = _enemy.CurrentState == EnemyStateType.Attack;
            if (isAttacking && !_wasAttacking) _startTime = Time.time;
            _wasAttacking = isAttacking;

            float elapsed = Time.time - _startTime;
            bool isCurled = isAttacking && elapsed < _enemy.Info.attackData.windup;
            Vector3 curled = Vector3.Scale(_originalScale, new Vector3(curlScale.x, curlScale.y, 1f));
            _visual.localScale = isCurled ? Vector3.Lerp(_originalScale, curled, elapsed / curlTime) : _originalScale;
        }

        private void OnDisable()
        {
            if (_visual != null) _visual.localScale = _originalScale;
        }
    }
}
