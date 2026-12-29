using System;
using Members.PSW._01.Code.PlayerSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>M이나 Tab으로 여닫는 전체 맵. 지상과 한 번이라도 들어간 방만 보인다. 게임 화면 위에 반투명하게 겹치고 플레이어의 현재 위치와 마지막으로 죽은 자리를 보여 준다. 들른 포탈은 PortalScreen이 표시한다. 열려 있어도 게임은 계속된다.</summary>
    // Esc로 맵을 닫는 프레임에 설정 창이 같이 열리지 않도록 설정 창보다 나중에 처리한다
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(UIDocument))]
    public class MapScreen : MonoBehaviour
    {
        private const string HiddenClass = "hidden";

        [SerializeField] private MapGenerator generator;
        [Tooltip("꺼져 있으면 맵을 열 수 없다. 설정 창이 열려 있거나 쓰러졌을 때 꺼진다")]
        [SerializeField] private PlayerInputSO playerInput;
        [Tooltip("맵 그림의 불투명도. 0이면 안 보이고 1이면 뒤가 비치지 않는다. 현재 위치 표시는 늘 또렷하다")]
        [Range(0f, 1f)] [SerializeField] private float opacity = 0.6f;

        public static bool IsOpen { get; private set; }

        /// <summary>키로 닫거나 쓰러져서 닫힐 때도 불린다</summary>
        public event Action OnClosed;

        private VisualElement _window;
        private VisualElement _frame;
        private VisualElement _picture;
        private VisualElement _image;
        private VisualElement _deathIcon;
        private VisualElement _playerIcon;
        private VisualElement _playerRing;
        private VisualElement _playerBody;
        private MapPicture _drawing;

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            _window = root.Q("window");
            _frame = root.Q("frame");
            _picture = root.Q("picture");
            _image = root.Q("image");
            _deathIcon = root.Q("death");
            _playerIcon = root.Q("player");
            _playerRing = root.Q("ring");
            _playerBody = root.Q("body");
            _image.style.opacity = opacity;
            _window.AddToClassList(HiddenClass);
            _frame.RegisterCallback<GeometryChangedEvent>(_ => FitPicture());
        }

        // 맵은 플레이 중에 바뀌지 않는다. 열 때 끊기지 않게 씬이 시작될 때 그려 둔다
        private void Start() => CreatePicture();

        // 플레이 중에 인스펙터에서 바꿔도 바로 보이게 한다
        private void OnValidate()
        {
            if (_image != null) _image.style.opacity = opacity;
        }

        private void OnDisable()
        {
            if (IsOpen) Close();
        }

        private void OnDestroy()
        {
            if (_drawing != null) Destroy(_drawing.Texture);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            bool isPressed = keyboard.mKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame;

            if (!IsOpen)
            {
                if (isPressed && playerInput.IsEnabled) Open();
            }
            // 맵을 켠 채 쓰러지면 저절로 닫는다
            else if (isPressed || keyboard.escapeKey.wasPressedThisFrame || !playerInput.IsEnabled)
            {
                Close();
            }
        }

        // 플레이어가 이번 프레임에 움직인 뒤의 위치를 쓴다
        private void LateUpdate()
        {
            if (!IsOpen) return;

            ShowDeath();
            Place(_playerIcon, generator.Player.position);
            AnimatePlayer();
        }

        public void Open()
        {
            IsOpen = true;
            _window.RemoveFromClassList(HiddenClass);
            _drawing.Apply();
            FitPicture();
        }

        public void Close()
        {
            IsOpen = false;
            _window.AddToClassList(HiddenClass);
            OnClosed?.Invoke();
        }

        private void CreatePicture()
        {
            _drawing = new MapPicture(generator.Ground, generator.Areas, generator.Zones);
            _image.style.backgroundImage = _drawing.Texture;

            Rect world = _drawing.World;
            _drawing.Reveal(Rect.MinMaxRect(world.xMin, MapTerrain.UndergroundTop, world.xMax, world.yMax));
            foreach (int area in generator.ExploredAreas)
                _drawing.Reveal(generator.Areas[area].inside);
            generator.OnExplored += HandleExplored;
        }

        private void HandleExplored(int area)
        {
            _drawing.Reveal(generator.Areas[area].inside);
            if (IsOpen) _drawing.Apply();
        }

        // 맵을 켠 채 그림자를 잡으면 바로 사라진다
        private void ShowDeath()
        {
            Vector2? position = generator.DeathPosition;
            _deathIcon.EnableInClassList(HiddenClass, position == null);
            if (position != null) Place(_deathIcon, position.Value);
        }

        /// <summary>맵 그림 위에서 월드 위치 position에 해당하는 자리로 icon을 옮긴다.</summary>
        public void Place(VisualElement icon, Vector2 position)
        {
            Vector2 ratio = Rect.PointToNormalized(_drawing.World, position);
            icon.style.left = Length.Percent(ratio.x * 100f);
            icon.style.top = Length.Percent((1f - ratio.y) * 100f);
        }

        /// <summary>그림의 비율을 지키면서 남은 자리에 꽉 차게 한다.</summary>
        private void FitPicture()
        {
            Rect area = _frame.contentRect;
            if (_drawing == null || !(area.width > 0f) || !(area.height > 0f)) return;

            float scale = Mathf.Min(area.width / _drawing.World.width, area.height / _drawing.World.height);
            _picture.style.width = _drawing.World.width * scale;
            _picture.style.height = _drawing.World.height * scale;
        }

        // 타격감으로 게임이 잠깐 멈춰도 끊기지 않게 실제 시간으로 움직인다
        private void AnimatePlayer()
        {
            float progress = Mathf.Repeat(Time.unscaledTime, 1.4f) / 1.4f;
            _playerRing.style.scale = Vector2.one * Mathf.Lerp(0.4f, 1.5f, progress);
            _playerRing.style.opacity = 1f - progress;
            // 고리가 한 번 퍼질 때마다 한 번 콩 뛴다
            _playerBody.style.translate = new Translate(0f, -10f * Mathf.Max(0f, Mathf.Sin(progress * Mathf.PI * 2f)));
        }
    }
}
