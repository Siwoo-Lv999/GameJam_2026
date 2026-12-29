using System.Collections.Generic;
using _LumenLib.PoolingSystem.Runtime;
using _LumenLib.ServiceLocatorSystem;
using Members.KJS._01.Scripts;
using Members.KJS._01.Scripts.Modules;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 베면 터지면서 적을 쏟아 내는 둥지. 나온 적을 모두 잡으면 시든다.
    /// 다 잡지 않고 멀리 떠나면 적을 거두고 처음으로 돌아간다.
    /// </summary>
    [RequireComponent(typeof(HealthModule), typeof(Collider2D))]
    public class HostNest : SealTarget
    {
        private const float BeatSpeed = 3f;
        private const float BeatAmount = 0.04f;

        [Tooltip("밑동이 기준점인 그림")]
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite openSprite;
        [Tooltip("터지기 전에만 보이는 알맹이")]
        [SerializeField] private GameObject core;
        [Tooltip("시들기 전에만 켜는 빛")]
        [SerializeField] private GameObject glow;
        [SerializeField] private Color burstColor = new(0.95f, 0.45f, 0.65f);
        [SerializeField] private Color witheredColor = new(0.4f, 0.4f, 0.45f);

        [Header("Guard")]
        [Tooltip("둥지에서 나오는 적. PoolManager에도 있어야 한다")]
        [SerializeField] private PoolingObjectDataSO[] guards;
        [SerializeField] private float guardSpacing = 1.6f;
        [SerializeField] private LayerMask groundMask;
        [Tooltip("플레이어가 이만큼 멀어지면 처음으로 돌아간다")]
        [SerializeField] private float resetDistance = 34f;

        private readonly List<EnemyPoolObject> _alive = new();
        private HealthModule _health;
        private Transform _player;
        private Sprite _closedSprite;

        private void Awake()
        {
            _health = GetComponent<HealthModule>();
            _closedSprite = body.sprite;
            _health.OnDamage += HandleDamage;
            _health.OnDead += Burst;
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.OnDamage -= HandleDamage;
                _health.OnDead -= Burst;
            }
            foreach (EnemyPoolObject guard in _alive)
                if (guard != null) guard.Enemy.OnEnemyDead -= HandleGuardDead;
        }

        private void Update()
        {
            if (IsBroken) return;

            // 적이 나와 있는 동안은 더 빨리 뛴다
            float beat = Mathf.Sin(Time.time * BeatSpeed * (_alive.Count > 0 ? 2.5f : 1f)) * BeatAmount;
            body.transform.localScale = new Vector3(1f + beat, 1f - beat, 1f);

            if (_alive.Count > 0 && Vector2.Distance(_player.position, transform.position) > resetDistance) Close();
        }

        private void HandleDamage() =>
            CombatParticles.Instance.Splash(body.bounds.center, Vector2.up, burstColor, 8);

        private void Burst()
        {
            GetComponent<Collider2D>().enabled = false;
            body.sprite = openSprite;
            core.SetActive(false);
            CombatParticles.Instance.Splash(body.bounds.center, Vector2.up, burstColor, 24);
            CombatParticles.Instance.Pulse(body.bounds.center, burstColor, 3f);

            _player = GameObject.FindGameObjectWithTag("Player").transform;
            PoolManager pool = ServiceLocator.Get<PoolManager>();
            for (int i = 0; i < guards.Length && pool != null; i++)
            {
                Vector2 floor = (Vector2)transform.position + Vector2.right * ((i - (guards.Length - 1) * 0.5f) * guardSpacing);
                // 옆자리가 벽에 막히면 둥지가 있던 자리에서 나온다
                if (!EnemySpawner.TryGetPosition(guards[i], floor, 0.05f, groundMask, out Vector2 position))
                    EnemySpawner.TryGetPosition(guards[i], transform.position, 0.05f, groundMask, out position);

                EnemyPoolObject guard = (EnemyPoolObject)pool.Pop(guards[i].ID, position);
                guard.Enemy.OnEnemyDead += HandleGuardDead;
                _alive.Add(guard);
            }

            // 적을 낼 수 없으면 문이 영영 잠기지 않게 한다
            if (_alive.Count == 0) Break();
        }

        private void HandleGuardDead(Enemy enemy)
        {
            enemy.OnEnemyDead -= HandleGuardDead;
            _alive.RemoveAll(guard => guard.Enemy == enemy);
            if (_alive.Count == 0) Break();
        }

        private void Close()
        {
            foreach (EnemyPoolObject guard in _alive)
            {
                guard.Enemy.OnEnemyDead -= HandleGuardDead;
                guard.ReturnToPool();
            }
            _alive.Clear();

            _health.Revive();
            GetComponent<Collider2D>().enabled = true;
            body.sprite = _closedSprite;
            core.SetActive(true);
        }

        protected override void ShowBroken(bool isInstant)
        {
            GetComponent<Collider2D>().enabled = false;
            body.sprite = openSprite;
            core.SetActive(false);
            body.color = witheredColor;
            body.transform.localScale = Vector3.one;
            glow.SetActive(false);
            if (!isInstant) CombatParticles.Instance.Pulse(body.bounds.center, burstColor, 4f);
        }
    }
}
