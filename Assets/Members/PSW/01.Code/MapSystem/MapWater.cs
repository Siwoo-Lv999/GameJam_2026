using System.Collections.Generic;
using Members.PSW._01.Code.PlayerSystem.Modules;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 웅덩이 하나에 찬 물. 바닥 모양을 따라 그리고 플레이어가 지나가면 물결이 인다.
    /// 플레이어가 잠겨 있는 동안 걷기와 낙하를 느리게 한다. 콜라이더는 없다.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class MapWater : MonoBehaviour
    {
        private const float Step = 0.25f;
        private const float LineWidth = 0.07f;
        // 타일 테두리가 울퉁불퉁해서 틈이 보이지 않게 조금 겹친다
        private const float Overlap = 0.1f;

        // 가만히 있을 때의 잔물결
        private const float WaveHeight = 0.03f;

        private const float Spread = 60f;
        private const float Stiffness = 14f;
        private const float Damping = 2.2f;
        private const float PushRadius = 0.7f;
        private const float PushScale = 0.05f;
        private const float MaxPushSpeed = 1f;
        // 이보다 빠르면 달리거나 대시한 것이 아니라 순간이동이다
        private const float TeleportSpeed = 80f;

        // 이 속도부터 물이 튀고, 최대 속도에서 가장 크게 튄다
        private const float MinSplashSpeed = 4f;
        private const float MaxSplashSpeed = 24f;
        private const float SplashGravity = 30f;
        private const float FootOffset = 0.55f;

        // 조명이 고르게 밝은 깊이. 그 바깥은 조명 프리팹의 Falloff만큼 번진다
        private const float LightDepth = 0.6f;

        // 물이 빠질 때 수면이 내려가는 속도
        private const float DrainSpeed = 1.6f;

        [SerializeField] private Transform player;
        [SerializeField] private Color color;
        [SerializeField] private ParticleSystem splashPrefab;
        [SerializeField] private Light2D lightPrefab;
        [Tooltip("왼쪽 끝부터 1칸 간격으로 잰 바닥 높이. 수면이 0이다")]
        [SerializeField] private float[] bottoms;
        [Tooltip("벽에 닿는 왼쪽, 오른쪽 끝에서 안으로 들어오는 폭")]
        [SerializeField] private Vector2 insets;

        private MeshRenderer _renderer;
        private Mesh _mesh;
        private Vector3[] _vertices;
        private float[] _floors;
        private float[] _heights;
        private float[] _speeds;
        private Vector2 _lastPlayer;
        private PlayerMover _mover;
        private bool _hasPlayer;
        private ParticleSystem _splash;
        private Transform _light;
        private bool _isDraining;
        // 물이 빠져 내려간 수면의 높이
        private float _level;

        /// <summary>물이 찬 범위 (월드)</summary>
        public Rect Area
        {
            get
            {
                float deepest = Mathf.Min(bottoms);
                return new Rect(transform.position.x, transform.position.y + deepest, bottoms.Length - 1, -deepest);
            }
        }

        public void Setup(Transform target, Color waterColor, ParticleSystem splash, Light2D surfaceLight,
            float[] floorHeights, Vector2 wallInsets)
        {
            player = target;
            color = waterColor;
            splashPrefab = splash;
            lightPrefab = surfaceLight;
            bottoms = floorHeights;
            insets = wallInsets;
        }

        // 플레이 중에 맵을 만들면 Awake가 Setup보다 먼저 불린다
        private void Start()
        {
            _renderer = GetComponent<MeshRenderer>();
            CreateMesh();
            CreateLight();
            _lastPlayer = player.position;
            _mover = player.GetComponentInChildren<PlayerMover>();
        }

        private void OnDestroy() => Destroy(_mesh);

        /// <summary>물을 뺀다. 다 빠지면 사라진다.</summary>
        public void Drain(bool isInstant)
        {
            if (isInstant) gameObject.SetActive(false);
            else _isDraining = true;
        }

        private void LowerLevel()
        {
            _level -= DrainSpeed * Time.fixedDeltaTime;
            _light.localPosition = Vector3.up * _level;
            if (_level > Mathf.Min(bottoms)) return;

            if (_hasPlayer) _mover.IsInWater = false;
            gameObject.SetActive(false);
        }

        private void FixedUpdate()
        {
            Vector2 position = player.position;
            Vector2 velocity = (position - _lastPlayer) / Time.fixedDeltaTime;
            float surface = transform.position.y + _level;
            Vector2 local = new(position.x - transform.position.x, position.y - surface);
            float lastFoot = _lastPlayer.y - surface - FootOffset;
            _lastPlayer = position;
            CheckPlayer(local);
            if (_isDraining) LowerLevel();

            if (!_renderer.isVisible) return;
            if (velocity.sqrMagnitude < TeleportSpeed * TeleportSpeed)
            {
                Push(local, velocity);
                bool isOver = local.x > 0f && local.x < bottoms.Length - 1;
                if (isOver && lastFoot > 0f && local.y <= FootOffset && -velocity.y >= MinSplashSpeed)
                    Splash(local.x, -velocity.y);
            }
            MoveWaves(Time.fixedDeltaTime);
        }

        private void Update()
        {
            if (_renderer.isVisible) UpdateMesh();
        }

        // 몸의 가운데가 수면 아래에 있으면 잠긴 것으로 본다
        private void CheckPlayer(Vector2 position)
        {
            bool isInside = position.x > 0f && position.x < bottoms.Length - 1 && position.y < 0f
                && position.y + _level > bottoms[Mathf.RoundToInt(position.x)] - 1f;
            if (isInside == _hasPlayer) return;

            _hasPlayer = isInside;
            _mover.IsInWater = isInside;
        }

        // 수면에 닿은 채 움직이면 진행 방향 앞은 솟고 뒤는 꺼진다. 뛰어들거나 나오면 가운데가 출렁인다
        private void Push(Vector2 position, Vector2 velocity)
        {
            if (Mathf.Abs(position.y) > PushRadius) return;

            Vector2 push = Vector2.ClampMagnitude(velocity * PushScale, MaxPushSpeed);
            for (int i = 0; i < _speeds.Length; i++)
            {
                float offset = (i * Step - position.x) / PushRadius;
                if (Mathf.Abs(offset) > 2f) continue;
                float strength = Mathf.Exp(-offset * offset) * Time.fixedDeltaTime * 12f;
                _speeds[i] += (push.y + push.x * offset) * strength;
            }
        }

        /// <summary>떨어진 자리의 수면이 꺼지고 양옆으로 물방울이 튄다. 빠를수록 크다.</summary>
        private void Splash(float x, float speed)
        {
            float power = Mathf.InverseLerp(MinSplashSpeed, MaxSplashSpeed, speed);
            for (int i = 0; i < _speeds.Length; i++)
            {
                float offset = i * Step - x;
                if (Mathf.Abs(offset) < 2f)
                    _speeds[i] -= Mathf.Exp(-offset * offset * 3f) * Mathf.Lerp(1.5f, 6f, power);
            }

            if (_splash == null) _splash = Instantiate(splashPrefab, transform);

            int count = Mathf.RoundToInt(Mathf.Lerp(8f, 36f, power));
            for (int i = 0; i < count; i++)
            {
                // 가운데는 높이, 바깥은 넓게 튄다
                float side = Random.Range(-1f, 1f);
                float up = Mathf.Lerp(4f, 12f, power) * Random.Range(0.45f, 1f) * (1f - Mathf.Abs(side) * 0.45f);
                Vector3 position = transform.position + new Vector3(x + side * 0.4f, _level);
                ParticleSystem.EmitParams drop = new()
                {
                    position = position,
                    velocity = new Vector3(side * Mathf.Lerp(1.8f, 4.5f, power), up),
                    startSize = Random.Range(0.08f, 0.16f) * Mathf.Lerp(1f, 1.5f, power),
                    startColor = Color.Lerp(new Color(color.r, color.g, color.b, 0.9f), Color.white, Random.Range(0.35f, 0.8f)),
                    // 수면으로 되떨어지는 순간 사라진다
                    startLifetime = up * 2f / SplashGravity
                };
                _splash.Emit(drop, 1);
            }
        }

        private void MoveWaves(float deltaTime)
        {
            int last = _heights.Length - 1;
            for (int i = 0; i <= last; i++)
            {
                float around = _heights[Mathf.Max(i - 1, 0)] + _heights[Mathf.Min(i + 1, last)] - _heights[i] * 2f;
                _speeds[i] += (around * Spread - _heights[i] * Stiffness - _speeds[i] * Damping) * deltaTime;
            }

            for (int i = 0; i <= last; i++)
                _heights[i] += _speeds[i] * deltaTime;
        }

        private void CreateMesh()
        {
            int count = Mathf.RoundToInt((bottoms.Length - 1) / Step) + 1;
            _floors = new float[count];
            _heights = new float[count];
            _speeds = new float[count];
            _vertices = new Vector3[count * 4];

            Color[] colors = new Color[_vertices.Length];
            // 수면은 밝은 줄로 그리고, 아래로 갈수록 짙어진다
            Color line = Color.Lerp(color, Color.white, 0.6f);
            line.a = Mathf.Lerp(color.a, 1f, 0.5f);
            Color deep = Color.Lerp(color, Color.black, 0.35f);
            deep.a = Mathf.Lerp(color.a, 1f, 0.45f);
            float deepest = Mathf.Min(bottoms);

            List<int> triangles = new();
            for (int i = 0; i < count; i++)
            {
                float x = i * Step;
                int left = Mathf.Min((int)x, bottoms.Length - 2);
                _floors[i] = Mathf.Lerp(bottoms[left], bottoms[left + 1], x - left) - Overlap;

                int vertex = i * 4;
                colors[vertex] = colors[vertex + 1] = line;
                colors[vertex + 2] = color;
                colors[vertex + 3] = Color.Lerp(color, deep, Mathf.Clamp01(_floors[i] / deepest));

                if (i == count - 1) continue;
                AddQuad(triangles, vertex);
                AddQuad(triangles, vertex + 2);
            }

            _mesh = new Mesh { name = "Water" };
            _mesh.MarkDynamic();
            UpdateMesh();
            _mesh.colors = colors;
            _mesh.SetTriangles(triangles, 0);
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        // 수면을 따라 물빛을 깔아 어두운 곳에서도 물이 보이게 한다
        private void CreateLight()
        {
            Light2D surfaceLight = Instantiate(lightPrefab, transform);
            _light = surfaceLight.transform;
            float left = insets.x, right = bottoms.Length - 1 - insets.y;
            surfaceLight.SetShapePath(new[]
            {
                new Vector3(left, -LightDepth), new Vector3(right, -LightDepth),
                new Vector3(right, 0f), new Vector3(left, 0f)
            });

            Color lightColor = color / color.maxColorComponent;
            lightColor.a = 1f;
            surfaceLight.color = lightColor;
        }

        private static void AddQuad(List<int> triangles, int top)
        {
            triangles.AddRange(new[] { top, top + 4, top + 1, top + 1, top + 4, top + 5 });
        }

        private void UpdateMesh()
        {
            for (int i = 0; i < _heights.Length; i++)
            {
                float x = Mathf.Clamp(i * Step, insets.x, bottoms.Length - 1 - insets.y);
                float worldX = transform.position.x + x;
                float wave = Mathf.Sin(worldX * 1.3f + Time.time * 1.6f) + Mathf.Sin(worldX * 2.9f - Time.time * 2.3f) * 0.5f;
                float top = _level + _heights[i] + wave * WaveHeight;
                float bottom = Mathf.Min(_floors[i], top);
                float lineBottom = Mathf.Max(top - LineWidth, bottom);

                int vertex = i * 4;
                _vertices[vertex] = new Vector3(x, top);
                _vertices[vertex + 1] = _vertices[vertex + 2] = new Vector3(x, lineBottom);
                _vertices[vertex + 3] = new Vector3(x, bottom);
            }

            _mesh.vertices = _vertices;
            _mesh.RecalculateBounds();
        }
    }
}
