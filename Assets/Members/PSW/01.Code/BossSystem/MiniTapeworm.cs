using System;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>보스가 낳는 새끼. 타겟에게 달려들어 스치고, 지나친 뒤 다시 돌아온다.</summary>
    [RequireComponent(typeof(MiniTapewormPoolObject))]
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

        public event Action<MiniTapeworm> OnDied;

        private WormMoveModule _move;
        private WormColliderModule _collider;
        private MiniTapewormPoolObject _poolObject;
        private AttackModule _attack;
        private HealthModule _health;
        private Transform _target;

        private bool _isPassing;
        private float _nextAttackTime;

        protected override void Awake()
        {
            base.Awake();

            _move = GetModule<WormMoveModule>();
            _collider = GetModule<WormColliderModule>();
            _poolObject = GetComponent<MiniTapewormPoolObject>();
            _attack = GetComponent<AttackModule>();
            _health = GetComponent<HealthModule>();
            _health.OnDead += Die;
        }

        private void OnDestroy() => _health.OnDead -= Die;

        /// <summary>풀에서 꺼낼 때마다 새로 태어난 것처럼 되돌린다. 위치를 옮긴 뒤에 부른다.</summary>
        public void Respawn()
        {
            _health.Revive();
            _isPassing = false;
            _nextAttackTime = 0f;
            _move.ResetBody();
            _collider.UpdateShapes();
        }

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

            if (Time.time >= _nextAttackTime && _attack.TryAttack(_move.HeadPosition, damage, PlayBite))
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

        private static void PlayBite(HealthModule target, Vector2 point) => BossSfx.PlayHit(BossSound.TaMiniAttack);

        private void Die()
        {
            BossSfx.Play(BossSound.TaMiniDeath);
            OnDied?.Invoke(this);
            _poolObject.ReturnToPool();
        }
    }
}
