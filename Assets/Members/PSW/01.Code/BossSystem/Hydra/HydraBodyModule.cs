using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    /// <summary>
    /// 히드라의 몸. 발은 바닥에 붙어 있고 줄기는 IK로 휘며, 끝의 입 둘레에 달린 촉수들을 데리고 움직인다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CustomCollider2D))]
    public class HydraBodyModule : MonoModule, IBossArea
    {
        [Header("Shape")]
        [Tooltip("몸 그림을 줄기를 따라 입히는 선. 그림의 왼쪽이 발, 오른쪽이 입")]
        [SerializeField] private LineRenderer line;
        [Tooltip("맞는 폭. 가로는 발(0)에서 입(1)까지, 세로는 선 굵기에 대한 비율")]
        [SerializeField] private AnimationCurve hitWidth = AnimationCurve.Constant(0f, 1f, 0.6f);
        [Tooltip("위쪽(+Y)이 줄기가 뻗는 방향")]
        [SerializeField] private Transform crown;
        [SerializeField] private HydraTentacle[] tentacles;
        [SerializeField] private float height = 4.6f;
        [Tooltip("높이보다 길수록 줄기가 더 휜다")]
        [SerializeField] private float length = 5f;
        [SerializeField, Range(0f, 120f)] private float maxBend = 35f;
        [SerializeField] private float crownRadius = 0.9f;

        [Header("Animation")]
        [Tooltip("반복해서 보여 줄 몸 그림. 왼쪽이 발, 오른쪽이 입")]
        [SerializeField] private Texture2D[] idleFrames;
        [SerializeField, Min(0.01f)] private float frameTime = 0.15f;
        [SerializeField] private Texture2D deadFrame;

        [Header("Move")]
        [Tooltip("플레이어 쪽으로 기우는 거리")]
        [SerializeField] private float lean = 1.2f;
        [SerializeField] private float leanSpeed = 2f;
        [Tooltip("무너질 때 주저앉는 빠르기")]
        [SerializeField] private float stunLeanSpeed = 6f;
        [SerializeField] private float swayAmount = 0.35f;
        [SerializeField] private float swaySpeed = 1.2f;

        [Header("Place")]
        [SerializeField] private LayerMask whatIsGround;
        [Tooltip("월드 좌표. 보스방이 넣어 준다. 크기가 0이면 주변에서 찾는다")]
        [SerializeField] private Rect moveArea;

        internal HydraArena Arena { get; private set; }

        private const int PointCount = 14;

        public Rect MoveArea { get => moveArea; set => moveArea = value; }
        public Vector2 FootPosition => transform.position;
        public Vector2 CrownPosition => crown.position;
        public IReadOnlyList<HydraTentacle> Tentacles => tentacles;

        /// <summary>잘리지 않아서 공격할 수 있는 촉수 수</summary>
        public int TentacleCount
        {
            get
            {
                int count = 0;
                foreach (HydraTentacle tentacle in tentacles)
                    if (!tentacle.IsCut) count++;
                return count;
            }
        }

        /// <summary>공격 중인 촉수가 하나도 없는지</summary>
        public bool IsAllIdle
        {
            get
            {
                foreach (HydraTentacle tentacle in tentacles)
                    if (!tentacle.IsIdle && !tentacle.IsCut) return false;
                return true;
            }
        }

        private readonly PhysicsShapeGroup2D _shapes = new();
        private readonly Vector3[] _linePoints = new Vector3[PointCount];

        private Material _material;
        private Texture2D _frame;
        private Boss _boss;
        private CustomCollider2D _collider;
        private IkChain _chain;
        private Vector2 _offset;
        private Color _color;
        private float _lineWidth;
        private bool _isLimp;
        private bool _isStunned;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _boss = owner as Boss;
            _collider = GetComponent<CustomCollider2D>();
            // 2D 셰이더는 선에 MaterialPropertyBlock을 쓰면 안 그려져서 머티리얼을 복사해 쓴다
            _material = new Material(line.sharedMaterial);
            line.sharedMaterial = _material;
            _color = line.startColor;
            _lineWidth = line.widthMultiplier;
            _chain = new IkChain(PointCount, maxBend);
            _offset = Vector2.up * height;
            _chain.Reset(FootPosition, FootPosition + _offset);
            line.positionCount = PointCount;
            UpdateShape();
        }

        // 보스방이 방 크기를 넣어 준 뒤에 불린다
        private void Start()
        {
            Land();
            Arena = new HydraArena(this);
        }

        private void OnDisable() => CancelAll();

        private void OnDestroy()
        {
            Arena?.Dispose();
            Destroy(_material);
        }

        // 공중에 놓여도 아래 바닥에 붙는다. 보스방 안이면 발판을 지나 방 바닥까지 내려간다
        private void Land()
        {
            Vector2 origin = transform.position;
            if (moveArea.height > 0f)
            {
                float top = origin.y;
                origin.y = moveArea.yMin + 0.5f;
                while (origin.y < top && Physics2D.OverlapPoint(origin, whatIsGround))
                    origin.y += 0.5f;
            }

            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 100f, whatIsGround);
            if (hit && hit.distance > 0f)
                transform.position = new Vector3(hit.point.x, hit.point.y, transform.position.z);

            _chain.Reset(FootPosition, FootPosition + _offset);
            UpdateShape();
            foreach (HydraTentacle tentacle in tentacles)
                tentacle.ResetPose();
        }

        /// <summary>벽에 막히기 전까지 옆으로 갈 수 있는 바닥 위의 점을 구한다.</summary>
        public Vector2 GetSidePoint(float side, float range)
        {
            RaycastHit2D wall = Physics2D.Raycast(CrownPosition, Vector2.right * side, range + 0.5f, whatIsGround);
            float distance = wall ? Mathf.Max(wall.distance - 0.5f, 0f) : range;
            return new Vector2(CrownPosition.x + side * distance, FootPosition.y);
        }

        /// <summary>쉬고 있는 촉수 중에서 그쪽을 향한 것을 고른다. 없으면 null.</summary>
        public HydraTentacle FindTentacle(Vector2 point)
        {
            HydraTentacle best = null;
            float bestDot = float.MinValue;
            Vector2 direction = (point - CrownPosition).normalized;

            foreach (HydraTentacle tentacle in tentacles)
            {
                float dot = Vector2.Dot(tentacle.RestDirection, direction);
                if (!tentacle.IsIdle || dot <= bestDot) continue;

                bestDot = dot;
                best = tentacle;
            }

            return best;
        }

        public void AddTentacle(HydraTentacle tentacle)
        {
            System.Array.Resize(ref tentacles, tentacles.Length + 1);
            tentacles[^1] = tentacle;
        }

        public void CancelAll()
        {
            Arena?.Cancel();
            foreach (HydraTentacle tentacle in tentacles)
                tentacle.Cancel();
        }

        public void SetTint(Color tint)
        {
            line.startColor = line.endColor = _color * tint;
            foreach (HydraTentacle tentacle in tentacles)
                tentacle.SetTint(tint);
        }

        /// <summary>힘이 빠져 주저앉는다. 죽을 때 쓴다.</summary>
        public void GoLimp()
        {
            _isLimp = true;
            foreach (HydraTentacle tentacle in tentacles)
                tentacle.GoLimp();
        }

        /// <summary>무너져서 잠깐 주저앉거나, 다시 일어난다.</summary>
        public void SetStunned(bool isStunned)
        {
            _isStunned = isStunned;
            foreach (HydraTentacle tentacle in tentacles)
            {
                if (isStunned) tentacle.GoLimp();
                else tentacle.WakeUp();
            }
        }

        private void Update()
        {
            Arena?.Tick();
            float side = _boss.Target == null ? 0f : Mathf.Clamp((_boss.Target.position.x - FootPosition.x) / 6f, -1f, 1f);
            Vector2 offset = _isLimp || _isStunned
                ? new Vector2(side * lean * 2f, height * 0.45f)
                : new Vector2(side * lean + Mathf.Sin(Time.time * swaySpeed) * swayAmount, height);
            _offset = Vector2.Lerp(_offset, offset, 1f - Mathf.Exp(-(_isStunned ? stunLeanSpeed : leanSpeed) * Time.deltaTime));

            _chain.Wave(Time.deltaTime * 0.5f, Time.time * swaySpeed);
            _chain.Solve(FootPosition, FootPosition + _offset, length);
            UpdateShape();
            UpdateFrame();
        }

        // 줄기는 IK로 휘어야 해서 스프라이트를 바꾸지 않고 선에 입힌 그림만 바꾼다
        private void UpdateFrame()
        {
            Texture2D frame = _isLimp ? deadFrame : idleFrames[(int)(Time.time / frameTime) % idleFrames.Length];
            if (frame == _frame) return;

            _frame = frame;
            _material.mainTexture = frame;
        }

        private void FixedUpdate()
        {
            _shapes.Clear();
            for (int i = 1; i < PointCount - 1; i++)
                _shapes.AddCircle(transform.InverseTransformPoint(_chain.Points[i]), Mathf.Max(GetWidth(i) * 0.5f, 0.05f));
            _shapes.AddCircle(transform.InverseTransformPoint(CrownPosition), crownRadius);

            _collider.SetCustomShapes(_shapes);
        }

        private float GetWidth(int index) => hitWidth.Evaluate(index / (PointCount - 1f)) * _lineWidth;

        private void UpdateShape()
        {
            for (int i = 0; i < PointCount; i++)
                _linePoints[i] = new Vector3(_chain.Points[i].x, _chain.Points[i].y, transform.position.z);

            line.SetPositions(_linePoints);
            line.widthMultiplier = _lineWidth;

            Vector2 direction = _chain.TipDirection;
            crown.SetPositionAndRotation(_linePoints[^1],
                Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f));
        }
    }
}
