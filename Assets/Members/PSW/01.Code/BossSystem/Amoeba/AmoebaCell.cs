using Members.PSW._01.Code.BossSystem.Hydra;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Amoeba
{
    /// <summary>군체를 이루는 아메바 하나. 어디로 갈지는 군체가 정하고, 여기서는 움직임과 겉모습을 맡는다.</summary>
    [RequireComponent(typeof(Collider2D), typeof(AttackModule), typeof(AmoebaHealthModule))]
    public class AmoebaCell : MonoBehaviour
    {
        [Tooltip("몸 그림과 핵을 담은 자식. 출렁이거나 녹을 때 이것만 늘어난다")]
        [SerializeField] private Transform visual;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer nucleus;
        [Tooltip("위족. 쉴 때는 몸 안에 숨는다")]
        [SerializeField] private HydraTentacle[] tentacles;

        [Header("Wobble")]
        [SerializeField] private float wobbleAmount = 0.05f;
        [SerializeField] private float wobbleSpeed = 2.2f;
        [Tooltip("핵이 바라보는 쪽으로 쏠리는 거리")]
        [SerializeField] private float nucleusShift = 0.25f;

        private const float BlinkInterval = 0.08f;

        public Vector2 Position => transform.position;
        public int TentacleCount => tentacles.Length;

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
        private Vector2 _velocity;
        private Vector2 _nucleusRest;
        private Vector2 _lookPoint;
        private Color _tint = Color.white;
        private Color _warningColor;
        private float _warningEndTime;
        private float _seed;
        private float _squash;
        private float _melt;

        private void Awake()
        {
            _collider = GetComponent<Collider2D>();
            _attack = GetComponent<AttackModule>();
            _nucleusRest = nucleus.transform.localPosition;
            _lookPoint = Position;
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

        /// <summary>납작해졌다가 출렁이며 돌아온다.</summary>
        public void Squash(float amount) => _squash = amount;

        public void Warn(Color color, float duration)
        {
            _warningColor = color;
            _warningEndTime = Time.time + duration;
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
            visual.localScale = new Vector3((1f + wobble) * (1f + _melt * 0.6f), (1f - wobble) * (1f - _melt * 0.85f), 1f);

            UpdateNucleus();
            UpdateColor();
        }

        private void UpdateNucleus()
        {
            Vector2 direction = transform.InverseTransformDirection((_lookPoint - Position).normalized);
            Transform target = nucleus.transform;
            target.localPosition = Vector2.Lerp(target.localPosition, _nucleusRest + direction * nucleusShift,
                1f - Mathf.Exp(-4f * Time.deltaTime));
        }

        private void UpdateColor()
        {
            bool isBlinkOn = Time.time < _warningEndTime && (int)(Time.time / BlinkInterval) % 2 == 0;
            Color color = isBlinkOn ? _warningColor : _tint;
            color.a = 1f - _melt;

            body.color = color;
            nucleus.color = new Color(_tint.r, _tint.g, _tint.b, color.a);
        }
    }
}
