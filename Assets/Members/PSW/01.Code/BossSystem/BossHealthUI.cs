using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>
    /// 보스 모양 체력바. 체력만큼만 그림을 남기고, 방금 잃은 체력은 잠깐 밝게 남았다가 줄어든다.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class BossHealthUI : MonoModule, IBossName
    {
        private const float BarWidth = 784f;

        [SerializeField] private string bossName;
        [Tooltip("기준 해상도 1920x1080. X는 화면 가운데에서 오른쪽으로, Y는 화면 아래에서 위로 떨어진 거리")]
        [SerializeField] private Vector2 position = new(0f, 14f);
        [Tooltip("이름까지 함께 커진다. 1이 원래 크기")]
        [SerializeField, Min(0.1f)] private float size = 1f;
        [Tooltip("같은 보스가 함께 나올 때 체력바를 나란히 놓는 간격. 0이면 나누지 않는다")]
        [SerializeField, Min(0f)] private float spacing;

        [Header("Image")]
        [SerializeField] private Sprite fillImage;
        [SerializeField] private Sprite trailImage;
        [SerializeField] private Sprite emptyImage;
        [Tooltip("체력이 줄어도 남는 머리. 비워도 된다")]
        [SerializeField] private Sprite headImage;
        [Tooltip("그림에서 체력이 0일 때와 가득 찼을 때의 가로 위치")]
        [SerializeField] private Vector2 fillRange = new(0f, BarWidth);

        [Header("Trail")]
        [Tooltip("마지막으로 맞은 뒤 잔상이 줄어들기 시작할 때까지의 시간")]
        [SerializeField, Min(0f)] private float trailDelay = 0.4f;
        [Tooltip("잔상이 1초에 줄어드는 양. 1이면 체력바 전체")]
        [SerializeField, Min(0.01f)] private float trailSpeed = 0.5f;

        // 나란히 놓을 체력바들. 함께 나온 보스끼리 자리를 나눈다
        private static readonly List<BossHealthUI> SideBySide = new();

        public string BossName => bossName;

        private HealthModule _health;
        private VisualElement _bar;
        private Label _nameLabel;
        private VisualElement _fill;
        private VisualElement _trail;

        private float _trailRatio = 1f;
        private float _delayLeft;
        private float _sideOffset;

        protected virtual float Ratio => _health.MaxHealth > 0 ? (float)_health.Health / _health.MaxHealth : 0f;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _health = owner.GetComponent<HealthModule>();
            _health.OnDamage += HandleDamage;
            _health.OnHeal += Refresh;
            _health.OnMaxHealthChanged += Refresh;

            if (spacing > 0f)
                SideBySide.Add(this);
        }

        protected virtual void OnDestroy()
        {
            SideBySide.Remove(this);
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

            SetImage(root.Q("fill-image"), fillImage);
            SetImage(root.Q("trail-image"), trailImage);
            SetImage(root.Q("empty"), emptyImage);
            SetImage(root.Q("head"), headImage);

            // 한쪽이 먼저 죽어도 남은 체력바가 움직이지 않게 처음 자리를 지킨다
            if (spacing > 0f)
                _sideOffset = (SideBySide.IndexOf(this) - (SideBySide.Count - 1) * 0.5f) * spacing;

            OnCreated(root);
            ApplyLayout();
            Refresh();
        }

        /// <summary>보스마다 다른 표시를 더할 때 쓴다.</summary>
        protected virtual void OnCreated(VisualElement root) { }

        private static void SetImage(VisualElement element, Sprite sprite)
        {
            if (sprite != null)
                element.style.backgroundImage = new StyleBackground(sprite);
        }

        // 플레이 중에 인스펙터에서 바꿔도 바로 보이게 한다
        private void OnValidate() => ApplyLayout();

        private void ApplyLayout()
        {
            if (_bar == null) return;

            _nameLabel.text = bossName;
            _bar.style.translate = new Translate(position.x + _sideOffset, -position.y);
            _bar.style.scale = new Scale(Vector2.one * size);
        }

        private void Update() => UpdateTrail(Time.deltaTime);

        protected void HandleDamage()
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

        private float GetWidth(float ratio)
        {
            if (ratio <= 0f) return 0f;
            return ratio >= 1f ? BarWidth : Mathf.Lerp(fillRange.x, fillRange.y, ratio);
        }
    }
}
