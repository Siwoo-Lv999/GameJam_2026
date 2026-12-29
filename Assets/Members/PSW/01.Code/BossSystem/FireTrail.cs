using System.Collections.Generic;
using _LumenLib.PoolingSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>돌진이 지나간 자리에 남는 불. 자리마다 잠깐 타다가 먼저 붙은 곳부터 꺼지고, 다 꺼지면 풀로 돌아간다.</summary>
    [RequireComponent(typeof(ParticleSystem), typeof(AttackModule))]
    public class FireTrail : PoolingObject
    {
        [Tooltip("한 자리에서 불이 타는 시간")]
        [SerializeField] private float burnTime = 3f;
        [Tooltip("불이 붙고 나서 닿으면 아프기까지의 시간")]
        [SerializeField] private float armTime = 0.2f;
        [Tooltip("불을 놓는 간격")]
        [SerializeField, Min(0.1f)] private float spacing = 0.9f;

        [Header("불꽃")]
        [Tooltip("한 자리에서 불꽃이 나오는 간격")]
        [SerializeField, Min(0.02f)] private float flameInterval = 0.12f;
        [SerializeField] private float flameRadius = 0.3f;
        [Tooltip("불꽃이 위로 올라가는 속도")]
        [SerializeField] private float riseSpeed = 1.8f;

        private readonly struct Fire
        {
            public readonly Vector2 position;
            public readonly float startTime;

            public Fire(Vector2 position, float startTime)
            {
                this.position = position;
                this.startTime = startTime;
            }
        }

        // 먼저 붙은 불이 앞에 있다
        private readonly List<Fire> _fires = new();

        private ParticleSystem _flame;
        private AttackModule _attack;
        private int _damage;
        private float _nextFlameTime;
        private float _endTime;

        private float FlameLifetime => _flame.main.startLifetime.constantMax;

        private void Awake()
        {
            _flame = GetComponent<ParticleSystem>();
            _attack = GetComponent<AttackModule>();
        }

        private void OnEnable() => Boss.OnAnyDefeated += Extinguish;
        private void OnDisable() => Boss.OnAnyDefeated -= Extinguish;

        public override void Init()
        {
            _fires.Clear();
            _nextFlameTime = 0f;
            _endTime = Time.time + FlameLifetime;
            _flame.Clear();
            _flame.Play();
        }

        /// <summary>첫 불을 붙인다. 꺼낸 바로 뒤에 부른다.</summary>
        public void Ignite(Vector2 position, int damage)
        {
            _damage = damage;
            AddFire(position);
        }

        /// <summary>마지막 불에서 position까지 일정한 간격으로 불을 잇는다.</summary>
        public void ExtendTo(Vector2 position)
        {
            if (_fires.Count == 0) return;

            Vector2 last = _fires[^1].position;
            while (Vector2.Distance(last, position) >= spacing)
            {
                last = Vector2.MoveTowards(last, position, spacing);
                AddFire(last);
            }
        }

        private void AddFire(Vector2 position)
        {
            _fires.Add(new Fire(position, Time.time));
            _endTime = Time.time + burnTime + FlameLifetime;
            EmitFlame(position);
        }

        // 보스를 잡은 뒤에 남은 불에 맞지 않게 한다
        private void Extinguish(Vector2 _)
        {
            _fires.Clear();
            _endTime = Time.time + FlameLifetime;
        }

        private void Update()
        {
            while (_fires.Count > 0 && Time.time >= _fires[0].startTime + burnTime)
                _fires.RemoveAt(0);

            if (Time.time >= _nextFlameTime)
            {
                _nextFlameTime = Time.time + flameInterval;
                foreach (Fire fire in _fires)
                    EmitFlame(fire.position);
            }

            if (Time.time >= _endTime) ReturnToPool();
        }

        private void FixedUpdate()
        {
            foreach (Fire fire in _fires)
            {
                if (Time.time < fire.startTime + armTime) break;
                if (_attack.TryAttack(fire.position, _damage)) break;
            }
        }

        private void EmitFlame(Vector2 position)
        {
            ParticleSystem.EmitParams emit = new()
            {
                position = position + Random.insideUnitCircle * flameRadius,
                velocity = Vector2.up * (riseSpeed * Random.Range(0.6f, 1f))
            };
            _flame.Emit(emit, 1);
        }
    }
}
