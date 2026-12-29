using System;
using _LumenLib.SoundSystem.Runtime;
using Members.PSW._01.Code.MapSystem;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.ScreenSystem;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.SettingSystem
{
    /// <summary>
    /// 사운드, 화면, 키, 데이터 탭이 있는 설정 창. SettingsMenu 프리팹을 씬에 놓으면 Esc로 열리고, 버튼 등에서 Open을 불러도 열린다.
    /// 저장된 음량은 창을 열지 않아도 씬이 시작될 때 적용된다.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class SettingsMenu : MonoBehaviour
    {
        private const string HiddenClass = "hidden";
        private const string SelectedTabClass = "tab--selected";

        private static readonly string[] Tabs = { "sound", "display", "keys", "data" };

        [SerializeField] private AudioMixer mixer;
        [Tooltip("게임 씬용. Esc로 열리고, 열려 있는 동안 게임과 플레이어 입력을 멈춘다. 끄면 Open으로만 열린다")]
        [SerializeField] private bool isPauseMenu = true;
        [Tooltip("열려 있는 동안 막을 플레이어 입력")]
        [SerializeField] private PlayerInputSO playerInput;
        [Tooltip("타이틀로 버튼이 여는 씬 이름. Build Settings에 들어 있어야 한다")]
        [SerializeField] private string titleSceneName = "TitleScene";
        [Tooltip("데이터 초기화가 지울 저장. 파일 이름이 게임 씬의 MapSaveManager와 같아야 한다")]
        [SerializeField] private MapSaveManager saveManager;
        [SerializeField] private SoundClipSO clickSound;

        public event Action OnOpened;
        public event Action OnClosed;

        public bool IsOpen { get; private set; }

        private VolumeSettings _volume;
        private DisplaySettings _display;

        private bool _isOpenRequested;
        private bool _isLeaving;
        private float _lastTimeScale;
        private bool _wasInputEnabled;

        private VisualElement _root;
        private VisualElement _window;
        private Toggle _fullscreen;
        private VisualElement _resolutionRow;
        private Label _resolutionValue;
        private Button _previousButton;
        private Button _nextButton;
        private Label _dataMessage;
        private Button _resetButton;
        private VisualElement _resetConfirm;
        private Button _resetCancel;

        private void Awake()
        {
            _volume = new VolumeSettings(mixer);
            _display = new DisplaySettings();
        }

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            _window = _root.Q("window");
            _window.AddToClassList(HiddenClass);

            foreach (string tab in Tabs)
                _root.Q<Button>($"{tab}-tab").clicked += () => SelectTab(tab);

            Button back = _root.Q<Button>("back-button");
            back.clicked += Close;
            back.FocusOnHover();

            // 타이틀에서 연 창에는 돌아갈 곳이 없으므로 숨긴다
            Button title = _root.Q<Button>("title-button");
            title.EnableInClassList(HiddenClass, !isPauseMenu);
            title.clicked += ReturnToTitle;
            title.FocusOnHover();

            _root.Query<Button>().ForEach(button => button.PlayOnClick(clickSound));
            _root.Q<Toggle>("fullscreen-toggle").PlayOnChange(clickSound);
            _root.KeepFocusOnEmptyClick();

            BindVolumes();
            BindDisplay();
            BindData();
        }

        // 믹서 값은 Awake에서 넣으면 유니티가 스냅샷 값으로 되돌린다
        private void Start() => _volume.ApplyAll();

        private void Update()
        {
            if (_isLeaving) return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (IsOpen) Close();
                // 맵, 대화, 상점이 열려 있을 때의 Esc는 그 창만 닫는다
                else _isOpenRequested = isPauseMenu && !MapScreen.IsOpen && !DialogueScreen.IsOpen && !ShopScreen.IsOpen;
            }

            // 타격감으로 잠깐 멈춘 중이면 풀린 뒤에 연다. 그대로 열면 닫을 때 멈춘 시간으로 되돌리게 된다
            if (_isOpenRequested && Time.timeScale > 0f) Open();
        }

        private void OnDisable()
        {
            if (IsOpen) Close();
        }

        public void Open()
        {
            _isOpenRequested = false;
            if (IsOpen) return;

            IsOpen = true;
            if (isPauseMenu) PauseGame();
            _display.Refresh();
            RefreshDisplay();
            SelectTab(Tabs[0]);
            _window.RemoveFromClassList(HiddenClass);
            _window.schedule.Execute(() => _root.Q<Button>($"{Tabs[0]}-tab").Focus());
            OnOpened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen) return;

            IsOpen = false;
            if (isPauseMenu) ResumeGame();
            PlayerPrefs.Save();
            _window.AddToClassList(HiddenClass);
            OnClosed?.Invoke();
        }

        private bool CanReturnToTitle()
        {
            if (Application.CanStreamedLevelBeLoaded(titleSceneName)) return true;

            Debug.LogError($"'{titleSceneName}' 씬이 Build Settings에 없어 타이틀로 갈 수 없습니다.", this);
            return false;
        }

        private void ReturnToTitle()
        {
            if (!CanReturnToTitle()) return;

            // 멈춘 시간은 이 씬이 사라지면서 창이 닫힐 때 되돌아온다
            _isLeaving = true;
            _window.SetEnabled(false);
            ScreenFader.LoadScene(titleSceneName);
        }

        private void PauseGame()
        {
            _lastTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            _wasInputEnabled = playerInput.IsEnabled;
            if (_wasInputEnabled) playerInput.SetDisable();
        }

        private void ResumeGame()
        {
            Time.timeScale = _lastTimeScale;
            if (_wasInputEnabled) playerInput.SetEnable();
        }

        private void SelectTab(string selected)
        {
            foreach (string tab in Tabs)
            {
                _root.Q($"{tab}-tab").EnableInClassList(SelectedTabClass, tab == selected);
                _root.Q($"{tab}-page").EnableInClassList(HiddenClass, tab != selected);
            }

            // 확인을 묻던 중에 탭을 옮기거나 창을 닫았으면 처음부터 다시 묻는다
            ShowResetConfirm(false);
        }

        private void BindVolumes()
        {
            foreach (string channel in VolumeSettings.Channels)
            {
                VisualElement row = _root.Q($"{channel}-volume");
                Slider slider = row.Q<Slider>();
                Label value = row.Q<Label>("value");

                slider.SetValueWithoutNotify(_volume.Get(channel) * 100f);
                value.text = Mathf.RoundToInt(slider.value).ToString();
                slider.RegisterValueChangedCallback(e =>
                {
                    _volume.Set(channel, e.newValue / 100f);
                    value.text = Mathf.RoundToInt(e.newValue).ToString();
                });
            }
        }

        private void BindDisplay()
        {
            _fullscreen = _root.Q<Toggle>("fullscreen-toggle");
            _resolutionRow = _root.Q("resolution-row");
            _resolutionValue = _root.Q<Label>("resolution-value");
            _previousButton = _root.Q<Button>("resolution-previous");
            _nextButton = _root.Q<Button>("resolution-next");

            _fullscreen.RegisterValueChangedCallback(e =>
            {
                _display.SetFullscreen(e.newValue);
                RefreshDisplay();
            });
            _previousButton.clicked += () => MoveResolution(-1);
            _nextButton.clicked += () => MoveResolution(1);
            RefreshDisplay();
        }

        private void MoveResolution(int step)
        {
            _display.MoveResolution(step);
            RefreshDisplay();
        }

        private void RefreshDisplay()
        {
            Vector2Int size = _display.Resolution;
            _fullscreen.SetValueWithoutNotify(_display.IsFullscreen);
            _resolutionValue.text = $"{size.x} x {size.y}";
            _resolutionRow.SetEnabled(!_display.IsFullscreen);
            _previousButton.SetEnabled(_display.HasPrevious);
            _nextButton.SetEnabled(_display.HasNext);
        }

        private void BindData()
        {
            _dataMessage = _root.Q<Label>("data-message");
            _resetButton = _root.Q<Button>("reset-button");
            _resetConfirm = _root.Q("reset-confirm");
            _resetCancel = _root.Q<Button>("reset-cancel");
            Button accept = _root.Q<Button>("reset-accept");

            _resetButton.clicked += () =>
            {
                ShowResetConfirm(true);
                // 실수로 지우지 않게 취소를 먼저 선택해 둔다
                _resetCancel.schedule.Execute(() => _resetCancel.Focus());
            };
            _resetCancel.clicked += () =>
            {
                ShowResetConfirm(false);
                _resetButton.schedule.Execute(() => _resetButton.Focus());
            };
            accept.clicked += ResetData;

            _resetButton.FocusOnHover();
            _resetCancel.FocusOnHover();
            accept.FocusOnHover();
        }

        private void ShowResetConfirm(bool isAsking)
        {
            _dataMessage.text = isAsking
                ? "정말 초기화할까요?\n지운 데이터는 되돌릴 수 없습니다."
                : "보스, 봉인, 재화, 강화 등 모든 진행 상황을 지웁니다.\n사운드와 화면 설정은 그대로 남습니다.";
            _resetButton.EnableInClassList(HiddenClass, isAsking);
            _resetConfirm.EnableInClassList(HiddenClass, !isAsking);
        }

        private void ResetData()
        {
            // 게임 씬에 남아 있으면 들고 있던 진행 상황이 다시 저장되므로 타이틀로 나가야 한다
            if (isPauseMenu && !CanReturnToTitle()) return;

            bool isReset = saveManager.ResetProgress();
            ShowResetConfirm(false);
            _dataMessage.text = isReset ? "초기화했습니다." : "초기화하지 못했습니다.";

            if (isReset && isPauseMenu) ReturnToTitle();
            else _resetButton.schedule.Execute(() => _resetButton.Focus());
        }
    }
}
