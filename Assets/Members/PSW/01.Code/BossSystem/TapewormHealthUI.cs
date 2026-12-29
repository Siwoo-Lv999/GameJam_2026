using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>촌충 모양 체력바. 꼬리부터 어두워지고, 방금 잃은 체력은 잠깐 밝게 남았다가 줄어든다.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class TapewormHealthUI : MonoModule, IBossName
    {
        private const int SegmentCount = 16;
        private const float SegmentSpacing = 39f;
        // 몸이 살짝 물결치는 모양
        private const float WaveHeight = 5f;
        private const float WaveStep = 0.75f;

        private const string TailTrailClass = "bar__tail--trail";
        private const string TailDeadClass = "bar__tail--dead";

        [SerializeField] private string bossName = "촌충";
        [Tooltip("기준 해상도 1920x1080. X는 화면 가운데에서 오른쪽으로, Y는 화면 아래에서 위로 떨어진 거리")]
        [SerializeField] private Vector2 position = new(0f, 18f);
        [Tooltip("이름까지 함께 커진다. 1이 원래 크기")]
        [SerializeField, Min(0.1f)] private float size = 1f;

        [Header("Trail")]
        [Tooltip("마지막으로 맞은 뒤 잔상이 줄어들기 시작할 때까지의 시간")]
        [SerializeField, Min(0f)] private float trailDelay = 0.4f;
        [Tooltip("잔상이 1초에 줄어드는 양. 1이면 체력바 전체")]
        [SerializeField, Min(0.01f)] private float trailSpeed = 0.5f;

        private readonly VisualElement[] _fills = new VisualElement[SegmentCount];
        private readonly VisualElement[] _trails = new VisualElement[SegmentCount];

        public string BossName => bossName;

        private HealthModule _health;
        private VisualElement _bar;
        private Label _nameLabel;
        private VisualElement _tail;
        private float _trailRatio = 1f;
        private float _delayLeft;

        private float Ratio => _health.MaxHealth > 0 ? (float)_health.Health / _health.MaxHealth : 0f;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _health = owner.GetComponent<HealthModule>();
            _health.OnDamage += HandleDamage;
            _health.OnHeal += Refresh;
            _health.OnMaxHealthChanged += Refresh;
        }

        private void OnDestroy()
        {
            if (_health == null) return;

            _health.OnDamage -= HandleDamage;
            _health.OnHeal -= Refresh;
            _health.OnMaxHealthChanged -= Refresh;
        }

        private void Start()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            _bar = root.Q("bar");
            _nameLabel = root.Q<Label>("name");
            _tail = root.Q("tail");
            CreateSegments(root.Q("segments"));
            ApplyLayout();
            Refresh();
        }

        // 플레이 중에 인스펙터에서 바꿔도 바로 보이게 한다
        private void OnValidate() => ApplyLayout();

        private void ApplyLayout()
        {
            if (_bar == null) return;

            _nameLabel.text = bossName;
            _bar.style.translate = new Translate(position.x, -position.y);
            _bar.style.scale = new Scale(Vector2.one * size);
        }

        private void Update() => UpdateTrail(Time.deltaTime);

        private void HandleDamage()
        {
            _delayLeft = trailDelay;
            Refresh();
        }

        private void UpdateTrail(float deltaTime)
        {
            if (_trailRatio <= Ratio) return;

            if (_delayLeft > 0f)
            {
                _delayLeft -= deltaTime;
                return;
            }

            _trailRatio = Mathf.MoveTowards(_trailRatio, Ratio, trailSpeed * deltaTime);
            Refresh();
        }

        // 머리에 가까운 마디가 위에 그려지도록 꼬리 쪽부터 넣는다
        private void CreateSegments(VisualElement parent)
        {
            for (int i = SegmentCount - 1; i >= 0; i--)
            {
                VisualElement segment = CreateElement("segment", parent);
                segment.style.left = i * SegmentSpacing;
                segment.style.top = Mathf.Sin(i * WaveStep) * WaveHeight;

                _trails[i] = CreateElement("segment__fill", segment);
                CreateElement("segment__image", _trails[i]).AddToClassList("segment__image--trail");

                _fills[i] = CreateElement("segment__fill", segment);
                CreateElement("segment__image", _fills[i]);
            }
        }

        private static VisualElement CreateElement(string className, VisualElement parent)
        {
            VisualElement element = new() { pickingMode = PickingMode.Ignore };
            element.AddToClassList(className);
            parent.Add(element);
            return element;
        }

        private void Refresh()
        {
            if (_tail == null) return;

            float ratio = Ratio;
            _trailRatio = Mathf.Max(_trailRatio, ratio);

            for (int i = 0; i < SegmentCount; i++)
            {
                SetFill(_fills[i], ratio * SegmentCount - i);
                SetFill(_trails[i], _trailRatio * SegmentCount - i);
            }

            _tail.EnableInClassList(TailTrailClass, ratio < 1f && _trailRatio >= 1f);
            _tail.EnableInClassList(TailDeadClass, _trailRatio < 1f);
        }

        private static void SetFill(VisualElement fill, float amount) =>
            fill.style.width = Length.Percent(Mathf.Clamp01(amount) * 100f);
    }
}
