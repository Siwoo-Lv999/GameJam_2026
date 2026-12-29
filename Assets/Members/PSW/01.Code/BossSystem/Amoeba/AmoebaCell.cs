using Members.PSW._01.Code.BossSystem.Hydra;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    /// <summary>군체를 이루는 아메바 하나. 어디로 갈지는 군체가 정하고, 여기서는 움직임과 겉모습을 맡는다.</summary>
    [RequireComponent(typeof(Collider2D), typeof(AttackModule), typeof(AmoebaHealthModule))]
    public class AmoebaCell : MonoBehaviour
    {
        [Tooltip("몸 그림을 담은 자식. 출렁이거나 녹을 때 이것만 늘어나고, 아메바가 돌아도 똑바로 서 있다")]
        [SerializeField] private Transform visual;
        [SerializeField] private SpriteRenderer body;
        [Tooltip("위족. 쉴 때는 몸 안에 숨는다")]
        [SerializeField] private HydraTentacle[] tentacles;

        [Header("Animation")]
        [Tooltip("반복해서 보여 줄 그림. 왼쪽을 보고 있다")]
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField, Min(0.01f)] private float frameTime = 0.15f;
        [Tooltip("튀어나갈 때 한 번 보여 줄 그림. 튀어나가는 방향에 맞춰 넣는다")]
        [SerializeField] private Sprite[] splitFrames;
        [SerializeField, Min(0.01f)] private float splitFrameTime = 0.12f;
        [Tooltip("2페이즈 보스로 바뀌는 그림. 가운데 아메바만 쓴다")]
        [SerializeField] private Sprite[] shiftFrames;

        [Header("Wobble")]
        [SerializeField] private float wobbleAmount = 0.05f;
        [SerializeField] private float wobbleSpeed = 2.2f;

        [Header("Damage")]
        [Tooltip("체력이 줄수록 이 색에 가까워진다")]
        [SerializeField] private Color hurtTint = new(0.85f, 0.35f, 0.32f);

        /// <summary>2페이즈로 바뀌는 과정에서 몸이 다 감싸인 때</summary>
        public const float WrapProgress = 2f / 3f;

        private const float BlinkInterval = 0.08f;
        // 바로 위아래를 볼 때 좌우로 계속 뒤집히지 않게 한다
        private const float FlipDistance = 0.4f;
        private const float SwellSharpness = 9f;

        public Vector2 Position => transform.position;
        public int TentacleCount => tentacles.Length;
        public bool IsFacingRight => body.flipX;
        /// <summary>체력이 남아 있고 사라지지도 않았는지</summary>
        public bool IsAlive => gameObject.activeSelf && !Health.IsDead;
        public AmoebaHealthModule Health => _health != null ? _health : _health = GetComponent<AmoebaHealthModule>();

        /// <summary>위족이 전부 몸 안으로 돌아왔는지</summary>
        public bool IsIdle
        {
            get
            {
                foreach (HydraTentacle tentacle in tentacles)
                    if (!tentacle.IsIdle) return false;
                return true;
            }
        }

        private Collider2D _collider;
        private AttackModule _attack;
        private AmoebaHealthModule _health;
        private Vector2 _velocity;
        private Vector2 _lookPoint;
        private Color _tint = Color.white;
        private Color _warningColor;
        private float _warningEndTime;
        private float _seed;
        private float _squash;
        private float _melt;
        private float _swell = 1f;
        private float _swellGoal = 1f;
        private int _sortingOrder;
        private float _splitStartTime = float.NegativeInfinity;
        private float _shift = -1f;

        private void Awake()
        {
            _collider = GetComponent<Collider2D>();
            _attack = GetComponent<AttackModule>();
            _lookPoint = Position;
            _sortingOrder = body.sortingOrder;
            _seed = transform.GetSiblingIndex() * 1.7f;
        }

        #region Command

        /// <summary>목표로 부드럽게 다가간다. time이 짧을수록 빠르다.</summary>
        public void Follow(Vector2 point, float angle, float time)
        {
            transform.position = Vector2.SmoothDamp(Position, point, ref _velocity, time);
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void LookAt(Vector2 point) => _lookPoint = point;

        public HydraTentacle GetTentacle(int index) => tentacles[index];

        public void CancelAttack()
        {
            foreach (HydraTentacle tentacle in tentacles)
                tentacle.Cancel();
        }

        /// <summary>몸에 닿은 대상을 때린다.</summary>
        public void HitBody(int damage) => _attack.TryAttack(Position, damage);

        /// <summary>둘레의 대상을 한 번 때린다. 몸보다 넓게 터질 때 쓴다.</summary>
        public void HitAround(float radius, int damage)
        {
            _attack.ChangeHitRange(radius);
            _attack.TryAttack(Position, damage);
        }

        /// <summary>사라졌던 아메바가 새 체력을 가지고 position에서 자라난다.</summary>
        public void Appear(Vector2 position, int maxHealth)
        {
            transform.position = position;
            gameObject.SetActive(true);
            Restore(maxHealth);

            _velocity = Vector2.zero;
            _warningEndTime = 0f;
            _swell = 0f;
            _swellGoal = 1f;
            _tint = Color.white;
            SetMelt(0f);
            SetCovering(false);

            foreach (HydraTentacle tentacle in tentacles)
                tentacle.ResetPose();
        }

        /// <summary>새 체력을 가득 채운다. 죽었으면 되살아난다.</summary>
        public void Restore(int maxHealth)
        {
            Health.SetMaxHealth(maxHealth);
            Health.Revive();
        }

        /// <summary>다시 Appear를 부를 때까지 없는 것으로 친다.</summary>
        public void Vanish()
        {
            CancelAttack();
            gameObject.SetActive(false);
        }

        /// <summary>몸을 서서히 부풀린다. 1이 원래 크기</summary>
        public void SetSwell(float scale) => _swellGoal = scale;

        /// <summary>화면을 가리는 동안에는 맨 앞에 그리고, 맞지 않으며, 위족을 숨긴다.</summary>
        public void SetCovering(bool isCovering, int sortingOrder = 0)
        {
            body.sortingOrder = isCovering ? sortingOrder : _sortingOrder;
            _collider.enabled = !isCovering;

            foreach (HydraTentacle tentacle in tentacles)
                tentacle.SetWidthScale(isCovering ? 0f : 1f);
        }

        /// <summary>납작해졌다가 출렁이며 돌아온다.</summary>
        public void Squash(float amount) => _squash = amount;

        public void Warn(Color color, float duration)
        {
            _warningColor = color;
            _warningEndTime = Time.time + duration;
        }

        /// <summary>튀어나가는 그림을 한 번 보여 준다.</summary>
        public void PlaySplit() => _splitStartTime = Time.time;

        /// <summary>2페이즈 보스로 바뀌는 그림을 보여 준다. 1이면 다 바뀐 것</summary>
        public void SetShift(float progress)
        {
            _shift = Mathf.Clamp01(progress);
            _collider.enabled = false;

            foreach (HydraTentacle tentacle in tentacles)
                tentacle.SetWidthScale(1f - _shift);
        }

        public void SetTint(Color tint) => _tint = tint;

        /// <summary>1에 가까울수록 퍼지며 녹아 없어진다. 녹기 시작하면 맞지 않는다.</summary>
        public void SetMelt(float progress)
        {
            _melt = Mathf.Clamp01(progress);
            _collider.enabled = _melt <= 0f;

            foreach (HydraTentacle tentacle in tentacles)
                tentacle.SetWidthScale(1f - _melt);
        }

        #endregion

        private void LateUpdate()
        {
            _squash = Mathf.Lerp(_squash, 0f, 1f - Mathf.Exp(-5f * Time.deltaTime));

            float wobble = Mathf.Sin(Time.time * wobbleSpeed + _seed) * wobbleAmount
                           + Mathf.Cos(Time.time * 22f) * _squash;
            _swell = Mathf.Lerp(_swell, _swellGoal, 1f - Mathf.Exp(-SwellSharpness * Time.deltaTime));
            visual.localScale = new Vector3((1f + wobble) * (1f + _melt * 0.6f) * _swell, (1f - wobble) * (1f - _melt * 0.85f) * _swell, 1f);

            visual.rotation = Quaternion.identity;

            UpdateFrame();
            UpdateColor();
        }

        private void UpdateFrame()
        {
            // 바뀌는 동안에는 보던 쪽을 그대로 본다
            if (_shift >= 0f)
            {
                body.sprite = shiftFrames[Mathf.Min((int)(_shift * shiftFrames.Length + 0.001f), shiftFrames.Length - 1)];
                return;
            }

            float splitFrame = (Time.time - _splitStartTime) / splitFrameTime;
            if (splitFrame < splitFrames.Length)
            {
                body.sprite = splitFrames[(int)splitFrame];
                body.flipX = false;
                return;
            }

            body.sprite = idleFrames[(int)(Time.time / frameTime + _seed) % idleFrames.Length];

            float distance = _lookPoint.x - Position.x;
            if (Mathf.Abs(distance) > FlipDistance)
                body.flipX = distance > 0f;
        }

        private void UpdateColor()
        {
            bool isBlinkOn = Time.time < _warningEndTime && (int)(Time.time / BlinkInterval) % 2 == 0;
            Color color = isBlinkOn ? _warningColor : _tint * (Health.IsDead ? Color.white : Color.Lerp(hurtTint, Color.white, Health.Ratio));
            color.a = _tint.a * (1f - _melt);

            body.color = color;
        }
    }
}
