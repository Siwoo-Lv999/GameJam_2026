using _LumenLib.PoolingSystem.Runtime;
using Members.KJS._01.Scripts.Modules;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>다친 플레이어가 다가오면 끌려가서 체력을 채운다. 체력이 가득하면 그 자리에 떠서 기다린다.</summary>
    public class HealthDrop : PoolingObject
    {
        private const float Drag = 5f;
        private const float HoverSpeed = 3f;
        private const float HoverHeight = 0.12f;

        [SerializeField, Min(1)] private int healAmount = 1;
        [Tooltip("튀어나온 뒤 끌려가기 시작할 때까지의 시간")]
        [SerializeField] private float pickupDelay = 0.4f;
        [SerializeField] private float pullRange = 4f;
        [SerializeField] private float pullAcceleration = 45f;
        [SerializeField] private float pickupRange = 0.5f;
        [SerializeField] private Color pickupColor = new(1f, 0.6f, 0.68f);
        [Tooltip("위아래로 떠다니는 그림")]
        [SerializeField] private Transform visual;

        private HealthModule _player;
        private Vector2 _velocity;
        private float _pullSpeed;
        private float _age;

        public override void Init()
        {
            _velocity = Vector2.zero;
            _pullSpeed = 0f;
            _age = 0f;
        }

        public void Launch(Vector2 velocity) => _velocity = velocity;

        private void Start()
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) _player = player.GetComponent<HealthModule>();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            visual.localPosition = Vector3.up * (Mathf.Sin(_age * HoverSpeed) * HoverHeight);

            if (_age >= pickupDelay && CanPull())
            {
                Pull();
                return;
            }

            _pullSpeed = 0f;
            _velocity *= Mathf.Exp(-Drag * Time.deltaTime);
            transform.position += (Vector3)(_velocity * Time.deltaTime);
        }

        private bool CanPull()
        {
            if (_player == null || _player.IsDead || _player.Health >= _player.MaxHealth) return false;
            // 끌려가기 시작했으면 멀어져도 놓치지 않는다
            return _pullSpeed > 0f || Vector2.Distance(_player.transform.position, transform.position) <= pullRange;
        }

        private void Pull()
        {
            _pullSpeed += pullAcceleration * Time.deltaTime;
            Vector2 target = _player.transform.position;
            Vector2 position = Vector2.MoveTowards(transform.position, target, _pullSpeed * Time.deltaTime);
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            if (Vector2.Distance(position, target) > pickupRange) return;

            _player.Heal(healAmount);
            CombatParticles.Instance.Pulse(target, pickupColor, 1.6f);
            CombatParticles.Instance.Splash(target, Vector2.up, pickupColor, 8);
            ReturnToPool();
        }
    }
}
