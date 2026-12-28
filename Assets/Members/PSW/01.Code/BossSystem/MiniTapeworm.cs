using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>보스가 낳는 새끼. 타겟에게 달려들어 스치고, 지나친 뒤 다시 돌아온다.</summary>
    public class MiniTapeworm : ModuleOwner
    {
        [SerializeField] private int damage = 1;
        [Tooltip("한 번 맞힌 뒤 다시 맞힐 수 있을 때까지의 시간")]
        [SerializeField] private float attackInterval = 1f;
        [Tooltip("개체마다 속도를 이 비율만큼 다르게 해서 서로 겹치지 않게 한다")]
        [SerializeField, Range(0f, 0.5f)] private float speedVariation = 0.2f;

        // PassDistance가 회전 반경(이동속도 / 회전속도)보다 작으면 타겟 주위를 계속 맴돌 수 있다
        private const float PassDistance = 1.5f;
        private const float ReturnDistance = 4f;

        private WormMoveModule _move;
        private AttackModule _attack;
        private HealthModule _health;
        private Transform _target;

        private bool _isPassing;
        private float _nextAttackTime;

        protected override void Awake()
        {
            base.Awake();

            _move = GetModule<WormMoveModule>();
            _attack = GetComponent<AttackModule>();
            _health = GetComponent<HealthModule>();
            _health.OnDead += Die;
        }

        private void OnDestroy() => _health.OnDead -= Die;

        public void Setup(Transform target, Rect moveArea)
        {
            _target = target;
            _move.MoveArea = moveArea;
            _move.SpeedMultiplier = Random.Range(1f - speedVariation, 1f + speedVariation);
        }

        private void Update()
        {
            if (_target == null) return;

            Chase();

            if (Time.time >= _nextAttackTime && _attack.TryAttack(_move.HeadPosition, damage))
                _nextAttackTime = Time.time + attackInterval;
        }

        private void Chase()
        {
            Vector2 toTarget = (Vector2)_target.position - _move.HeadPosition;
            float distance = toTarget.magnitude;

            if (_isPassing)
            {
                _isPassing = distance < ReturnDistance;
                return;
            }

            _move.SetDirection(toTarget);
            _isPassing = distance <= PassDistance;
        }

        private void Die() => Destroy(gameObject);
    }
}
