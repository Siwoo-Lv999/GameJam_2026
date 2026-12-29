using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.BossSystem.Hydra
{
    /// <summary>
    /// 히드라 모양 체력바. 몸 색이 발 쪽부터 빠지고, 방금 잃은 체력은 잠깐 밝게 남았다가 줄어든다.
    /// 위의 버섯은 재생시키는 발광 버섯이 몇 개 살아 있는지 보여 준다.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class HydraHealthUI : MonoModule, IBossName
    {
        // 색 그림에서 입 쪽 외곽선 폭, 색이 끝나는 폭, 그림 전체 폭
        private const float LiquidStart = 10f;
        private const float LiquidEnd = 609f;
        private const float LiquidWidth = 700f;

        private const float MushroomSpacing = 46f;
        // 몸통이 발 쪽으로 가늘어지는 만큼 내린다
        private const float MushroomDrop = 1.5f;
        private const string MushroomClass = "mushroom";
        private const string MushroomOffClass = "mushroom--off";

        private static readonly float[] MushroomAngles = { -9f, -4f, 0f, 5f, 10f };

        [SerializeField] private string bossName = "히드라";
        [Tooltip("기준 해상도 1920x1080. X는 화면 가운데에서 오른쪽으로, Y는 화면 아래에서 위로 떨어진 거리")]
        [SerializeField] private Vector2 position = new(0f, 28f);
        [Tooltip("이름까지 함께 커진다. 1이 원래 크기")]
        [SerializeField, Min(0.1f)] private float size = 1f;

        [Header("Trail")]
        [Tooltip("마지막으로 맞은 뒤 잔상이 줄어들기 시작할 때까지의 시간")]
        [SerializeField, Min(0f)] private float trailDelay = 0.4f;
        [Tooltip("잔상이 1초에 줄어드는 양. 1이면 체력바 전체")]
        [SerializeField, Min(0.01f)] private float trailSpeed = 0.5f;

        public string BossName => bossName;

        private HealthModule _health;
        private MushroomModule _mushroom;

        private VisualElement _bar;
        private Label _nameLabel;
        private VisualElement _fill;
        private VisualElement _trail;
        private VisualElement _mushrooms;

        private float _trailRatio = 1f;
        private float _delayLeft;
        private int _shownMushroom = -1;

        private float Ratio => _health.MaxHealth > 0 ? (float)_health.Health / _health.MaxHealth : 0f;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _mushroom = owner.GetModule<MushroomModule>();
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
            _fill = root.Q("fill");
            _trail = root.Q("trail");
            _mushrooms = root.Q("mushrooms");

            CreateMushrooms();
            ApplyLayout();
            Refresh();
            RefreshMushrooms();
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

        private void Update()
        {
            UpdateTrail(Time.deltaTime);
            RefreshMushrooms();
        }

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

        private void Refresh()
        {
            if (_bar == null) return;

            float ratio = Ratio;
            _trailRatio = Mathf.Max(_trailRatio, ratio);
            _fill.style.width = GetWidth(ratio);
            _trail.style.width = GetWidth(_trailRatio);
        }

        private static float GetWidth(float ratio)
        {
            if (ratio <= 0f) return 0f;
            return ratio >= 1f ? LiquidWidth : Mathf.Lerp(LiquidStart, LiquidEnd, ratio);
        }

        private void CreateMushrooms()
        {
            _mushrooms.style.width = 42f + (_mushroom.MaxCount - 1) * MushroomSpacing;
            for (int i = 0; i < _mushroom.MaxCount; i++)
            {
                VisualElement icon = new() { pickingMode = PickingMode.Ignore };
                icon.AddToClassList(MushroomClass);
                icon.style.left = i * MushroomSpacing;
                icon.style.top = i * MushroomDrop;
                icon.style.rotate = new Rotate(MushroomAngles[i % MushroomAngles.Length]);
                _mushrooms.Add(icon);
            }
        }

        private void RefreshMushrooms()
        {
            if (_shownMushroom == _mushroom.AliveCount) return;

            _shownMushroom = _mushroom.AliveCount;
            for (int i = 0; i < _mushrooms.childCount; i++)
                _mushrooms[i].EnableInClassList(MushroomOffClass, i >= _shownMushroom);
        }
    }
}
