using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.BossSystem.Hydra;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    /// <summary>투판바이러스의 몸. 육각형 머리로 떠다니고, 아래로 늘어진 꼬리는 IK로 따라온다.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class TupanBodyModule : MonoModule, IBossArea
    {
        [Tooltip("머리 그림과 꼭짓점들을 담은 자식")]
        [SerializeField] private Transform head;
        [SerializeField] private SpriteRenderer headRenderer;
        [SerializeField] private HydraTentacle tail;

        [Header("Move")]
        [SerializeField] private float moveSpeed = 4f;
        [Tooltip("플레이어와 가로로 이만큼 떨어진 곳을 맴돈다")]
        [SerializeField] private float keepDistance = 6f;
        [Tooltip("플레이어보다 이만큼 위에 떠 있는다")]
        [SerializeField] private float hoverHeight = 4f;
        [Tooltip("멈추고 출발할 때 걸리는 시간")]
        [SerializeField] private float smoothTime = 0.35f;
        [Tooltip("움직이는 쪽으로 기우는 정도")]
        [SerializeField] private float tilt = 2.5f;
        [SerializeField] private float floatAmount = 0.2f;
        [SerializeField] private float floatSpeed = 1.8f;

        [Header("Place")]
        [Tooltip("벽과 이만큼 떨어진다")]
        [SerializeField] private float wallMargin = 2.5f;
        [Tooltip("월드 좌표. 앞 페이즈나 보스방이 넣어 준다. 크기가 0이면 벽을 신경 쓰지 않는다")]
        [SerializeField] private Rect moveArea;

        private const float BlinkInterval = 0.08f;

        public Rect MoveArea { get => moveArea; set => moveArea = value; }
        public Vector2 Position => transform.position;
        public HydraTentacle Tail => tail;

        private Collider2D _collider;
        private Vector2 _goal;
        private Vector2 _velocity;
        private float _speed;
        private float _scale;
        private float _shake;
        private Color _warningColor;
        private float _warningEndTime;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);

            _collider = owner.GetComponent<Collider2D>();
            _goal = Position;
            _speed = moveSpeed;
            // 등장할 때 커지며 나타난다
            SetScale(0f);
            SetHittable(false);
        }

        /// <summary>플레이어 둘레를 떠다닌다. 매 프레임 부른다.</summary>
        public void Drift(Vector2 target)
        {
            float side = Position.x < target.x ? -1f : 1f;
            MoveTo(target + new Vector2(side * keepDistance, hoverHeight), moveSpeed);
        }

        public void MoveTo(Vector2 point, float speed)
        {
            _goal = ClampToArea(point);
            _speed = speed;
        }

        public void Stop() => _goal = Position;

        public bool IsNear(Vector2 point, float distance) => Vector2.Distance(Position, ClampToArea(point)) <= distance;

        public void SetHittable(bool isHittable) => _collider.enabled = isHittable;

        /// <summary>0이면 보이지 않고 1이면 원래 크기</summary>
        public void SetScale(float scale)
        {
            _scale = Mathf.Clamp01(scale);
            head.localScale = Vector3.one * _scale;
            tail.SetWidthScale(_scale);
        }

        /// <summary>머리를 떤다. 0을 넣으면 멈춘다.</summary>
        public void SetShake(float amount) => _shake = amount;

        public void Warn(Color color, float duration)
        {
            _warningColor = color;
            _warningEndTime = Time.time + duration;
        }

        private void Update()
        {
            transform.position = Vector2.SmoothDamp(Position, _goal, ref _velocity, smoothTime, _speed);
            transform.rotation = Quaternion.Euler(0f, 0f, -_velocity.x * tilt);

            float bob = Mathf.Sin(Time.time * floatSpeed) * floatAmount;
            head.localPosition = new Vector3(Mathf.Sin(Time.time * 55f) * _shake, bob, 0f);

            bool isBlinkOn = Time.time < _warningEndTime && (int)(Time.time / BlinkInterval) % 2 == 0;
            headRenderer.color = isBlinkOn ? _warningColor : Color.white;
        }

        private Vector2 ClampToArea(Vector2 point)
        {
            if (moveArea.width <= 0f || moveArea.height <= 0f) return point;

            Vector2 half = Vector2.Max(moveArea.size * 0.5f - Vector2.one * wallMargin, Vector2.zero);
            Vector2 center = moveArea.center;
            return new Vector2(Mathf.Clamp(point.x, center.x - half.x, center.x + half.x),
                Mathf.Clamp(point.y, center.y - half.y, center.y + half.y));
        }
    }
}
