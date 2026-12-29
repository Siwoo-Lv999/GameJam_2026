using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>
    /// 꼬리 쪽 마디 하나를 이따금 부풀려 약점으로 드러낸다. 그 마디가 갈고리에 뚫리면 거기서부터 꼬리까지 잘려 나가고,
    /// 남은 몸은 짧아진 만큼 빨라진다.
    /// </summary>
    public class SegmentCutModule : MonoModule
    {
        [Header("Swell")]
        [Tooltip("마디가 가라앉거나 기절에서 깬 뒤 다음 마디가 부풀 때까지의 시간")]
        [SerializeField] private float swellInterval = 5f;
        [Tooltip("부풀어 있는 시간. 이 안에 뚫어야 잘린다")]
        [SerializeField] private float swellTime = 4f;
        [SerializeField, Min(1f)] private float swellScale = 1.7f;
        [SerializeField] private Color swellColor = new(1f, 0.55f, 0.45f);

        [Header("Cut")]
        [Tooltip("한 번에 잘리는 마디 수 (최소, 최대)")]
        [SerializeField] private Vector2Int cutCount = new(3, 5);
        [Tooltip("머리를 빼고 이만큼은 남는다. 여기까지 짧아지면 더 부풀지 않는다")]
        [SerializeField, Min(2)] private int minSegments = 5;
        [Tooltip("한 번 잘릴 때마다 빨라지는 비율")]
        [SerializeField, Min(0f)] private float speedPerCut = 0.1f;

        [Header("Severed")]
        [Tooltip("잘린 마디가 튀어 오르는 속도 (옆, 위)")]
        [SerializeField] private Vector2 throwSpeed = new(4f, 7f);
        [SerializeField] private float throwGravity = 22f;
        [Tooltip("잘린 뒤 첫 마디가 터질 때까지의 시간")]
        [SerializeField] private float popDelay = 0.3f;
        [Tooltip("다음 마디가 이어서 터지는 간격")]
        [SerializeField] private float popInterval = 0.08f;
        [Tooltip("잘린 곳이 터지는 크기. 클수록 살점이 많이 튄다")]
        [SerializeField] private float cutBurstRadius = 1.8f;
        [Tooltip("잘린 마디 하나가 터지는 크기")]
        [SerializeField] private float popBurstRadius = 1.1f;

        private const float GrowSpeed = 3f;
        private const float PulseSpeed = 10f;
        // 벽에서 다 나온 뒤 다시 부풀 수 있을 때까지의 시간
        private const float SurfaceDelay = 1f;

        private struct Severed
        {
            public Transform transform;
            public Vector2 velocity;
            public float spin;
            public float popTime;
        }

        private readonly List<Severed> _severed = new();

        private Boss _boss;
        private WormMoveModule _move;
        private StaggerModule _stagger;
        private BossBurstModule _burst;
        private HealthModule _health;

        private int _index;
        private SpriteRenderer _renderer;
        private Color _baseColor;
        private float _swell;
        private float _nextTime;

        private bool CanSwell => _move.Bodies.Count - 1 > minSegments;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _boss = owner as Boss;
            _move = owner.GetModule<WormMoveModule>();
            _stagger = owner.GetModule<StaggerModule>();
            _burst = owner.GetModule<BossBurstModule>();
            _health = owner.GetComponent<HealthModule>();
        }

        // 싸움이 시작되자마자 부풀지 않게 한다
        private void Start() => _nextTime = Time.time + swellInterval;

        // 잘린 마디는 보스의 자식이 아니라서 보스가 먼저 사라지면 직접 치운다
        private void OnDestroy()
        {
            foreach (Severed piece in _severed)
                if (piece.transform != null) Destroy(piece.transform.gameObject);
        }

        /// <summary>부푼 마디부터 꼬리까지 잘라 낸다.</summary>
        public void Cut()
        {
            if (_renderer == null) return;

            int index = _index;
            Vector2 side = Vector2.Perpendicular(_move.Positions[index - 1] - _move.Positions[index]).normalized;
            Calm();

            for (int i = index; i < _move.Bodies.Count; i++)
                Throw(_move.Bodies[i], i - index, side);

            _burst.BurstAt(_move.Positions[index], cutBurstRadius);
            _move.RemoveFrom(index);
            _move.SpeedScale += speedPerCut;
        }

        private void Throw(Rigidbody2D body, int order, Vector2 side)
        {
            body.simulated = false;
            body.transform.SetParent(null, true);

            // 번갈아 양옆으로 흩어진다
            float sign = order % 2 == 0 ? 1f : -1f;
            _severed.Add(new Severed
            {
                transform = body.transform,
                velocity = side * (sign * Random.Range(0.5f, 1f) * throwSpeed.x) + Vector2.up * (Random.Range(0.6f, 1f) * throwSpeed.y),
                spin = sign * Random.Range(180f, 420f),
                popTime = Time.time + popDelay + order * popInterval
            });
        }

        private void Update()
        {
            UpdateSevered();

            if (_health.IsDead || _stagger.IsStaggered || _boss.Target == null)
            {
                if (_renderer != null) Calm();
                _nextTime = Time.time + swellInterval;
                return;
            }

            // 벽 속에 있는 마디는 뚫을 수 없으므로 다 나올 때까지 미룬다
            if (_move.IsBuried)
            {
                if (_renderer != null) Calm();
                _nextTime = Mathf.Max(_nextTime, Time.time + SurfaceDelay);
                return;
            }

            if (_renderer != null) UpdateSwell();
            else if (Time.time >= _nextTime && CanSwell) Swell();
        }

        private void Swell()
        {
            int count = _move.Bodies.Count;
            _index = Mathf.Max(count - Random.Range(cutCount.x, cutCount.y + 1), minSegments + 1);
            _renderer = _move.Bodies[_index].GetComponent<SpriteRenderer>();
            _baseColor = _renderer.color;
            _swell = 0f;
            _nextTime = Time.time + swellTime;
            _stagger.MoveMark(_move.Positions[_index]);
            _stagger.SetExposed(true);
        }

        private void UpdateSwell()
        {
            if (Time.time >= _nextTime)
            {
                Calm();
                _nextTime = Time.time + swellInterval;
                return;
            }

            _swell = Mathf.MoveTowards(_swell, 1f, GrowSpeed * Time.deltaTime);
            float pulse = Mathf.Sin(Time.time * PulseSpeed);
            _move.SetGrowth(_index, Mathf.Lerp(1f, swellScale + pulse * 0.1f, _swell));
            _renderer.color = Color.Lerp(_baseColor, _baseColor * swellColor, _swell * (0.6f + pulse * 0.4f));
        }

        // 마디가 물리 주기로 움직인 뒤의 자리에 표시를 붙인다
        private void LateUpdate()
        {
            if (_renderer != null) _stagger.MoveMark(_renderer.transform.position);
        }

        private void Calm()
        {
            _move.SetGrowth(_index, 1f);
            _renderer.color = _baseColor;
            _renderer = null;
            _stagger.SetExposed(false);
        }

        private void UpdateSevered()
        {
            for (int i = _severed.Count - 1; i >= 0; i--)
            {
                Severed piece = _severed[i];
                if (Time.time >= piece.popTime)
                {
                    _burst.BurstAt(piece.transform.position, popBurstRadius);
                    BossSfx.Play(BossSound.TaMiniDeath);
                    Destroy(piece.transform.gameObject);
                    _severed.RemoveAt(i);
                    continue;
                }

                piece.velocity += Vector2.down * (throwGravity * Time.deltaTime);
                piece.transform.position += (Vector3)(piece.velocity * Time.deltaTime);
                piece.transform.Rotate(0f, 0f, piece.spin * Time.deltaTime);
                _severed[i] = piece;
            }
        }
    }
}
