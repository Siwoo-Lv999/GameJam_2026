using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using Members.PSW._01.Code.MapSystem;
using Members.PSW._01.Code.ScreenSystem;
using Members.PSW._01.Code.SettingSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.TitleSystem
{
    /// <summary>타이틀 화면의 시작, 설정, 나가기 버튼을 처리한다. 설정 창은 SettingsMenu가 따로 맡는다.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class TitleMenu : MonoBehaviour
    {
        private const string HiddenClass = "hidden";

        [Tooltip("화면에 크게 보이는 게임 이름")]
        [SerializeField] private string gameTitle = "GameJam";
        [Tooltip("게임 이름의 글자 크기. 1920x1080 화면 기준")]
        [SerializeField, Range(50f, 350f)] private float titleSize = 185f;
        [Tooltip("띄어쓰기 여백에 더할 크기. 글자 크기의 %이고, 0이면 폰트 기본 여백이고, 음수면 좁아진다")]
        [SerializeField, Range(-50f, 200f)] private float titleWordSpacing;
        [Tooltip("시작을 누르면 열 씬 이름. Build Settings에 들어 있어야 한다")]
        [SerializeField] private string gameSceneName = "LumenScene";
        [Tooltip("저장된 진행이 없을 때 권하는 튜토리얼 씬 이름. Build Settings에 들어 있어야 한다")]
        [SerializeField] private string tutorialSceneName = "TutorialScene";
        [Tooltip("파일 이름이 게임 씬의 MapSaveManager와 같아야 한다")]
        [SerializeField] private MapSaveManager saveManager;
        [SerializeField] private SettingsMenu settingsMenu;
        [SerializeField] private SoundClipSO clickSound;
        [Tooltip("타이틀에 있는 동안 반복해서 나온다")]
        [SerializeField] private SoundClipSO bgm;

        private VisualElement _screen;
        private VisualElement _menu;
        private VisualElement _tutorialConfirm;
        private Button _startButton;
        private Button _tutorialAccept;
        private Button _settingsButton;
        private bool _isStarting;

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            _screen = root.Q("screen");
            _menu = root.Q("menu");
            _settingsButton = root.Q<Button>("settings-button");
            _tutorialConfirm = root.Q("tutorial-confirm");
            _tutorialAccept = root.Q<Button>("tutorial-accept");
            _startButton = root.Q<Button>("start-button");

            ApplyTitle();
            _startButton.clicked += StartGame;
            _tutorialAccept.clicked += () => LoadScene(tutorialSceneName);
            root.Q<Button>("tutorial-decline").clicked += () => LoadScene(gameSceneName);
            _tutorialConfirm.RegisterCallback<NavigationCancelEvent>(_ => ShowTutorialConfirm(false));
            _settingsButton.clicked += settingsMenu.Open;
            root.Q<Button>("quit-button").clicked += Quit;
            settingsMenu.OnOpened += HandleSettingsOpened;
            settingsMenu.OnClosed += HandleSettingsClosed;

            root.Query<Button>().ForEach(button =>
            {
                button.FocusOnHover();
                button.PlayOnClick(clickSound);
            });
            root.KeepFocusOnEmptyClick();

            _startButton.schedule.Execute(() => _startButton.Focus());
        }

        private void Start()
        {
            if (ServiceLocator.TryGet(out SoundManager sound)) sound.Play(bgm);
        }

        private void OnDisable()
        {
            settingsMenu.OnOpened -= HandleSettingsOpened;
            settingsMenu.OnClosed -= HandleSettingsClosed;
        }

        private void ApplyTitle()
        {
            Label label = GetComponent<UIDocument>().rootVisualElement?.Q<Label>("game-title");
            if (label == null) return;

            label.text = gameTitle;
            label.style.fontSize = titleSize;
            label.style.wordSpacing = titleWordSpacing;
        }

#if UNITY_EDITOR
        // 인스펙터에서 고치면 게임 뷰에 바로 보인다
        private void OnValidate() => ApplyTitle();
#endif

        private void HandleSettingsOpened() => _screen.AddToClassList(HiddenClass);

        private void HandleSettingsClosed()
        {
            _screen.RemoveFromClassList(HiddenClass);
            _settingsButton.schedule.Execute(() => _settingsButton.Focus());
        }

        private void StartGame()
        {
            if (saveManager.HasProgress) LoadScene(gameSceneName);
            else ShowTutorialConfirm(true);
        }

        private void ShowTutorialConfirm(bool isAsking)
        {
            if (_isStarting) return;

            _menu.EnableInClassList(HiddenClass, isAsking);
            _tutorialConfirm.EnableInClassList(HiddenClass, !isAsking);
            Button focused = isAsking ? _tutorialAccept : _startButton;
            focused.schedule.Execute(() => focused.Focus());
        }

        private void LoadScene(string sceneName)
        {
            if (_isStarting) return;

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"'{sceneName}' 씬이 Build Settings에 없어 시작할 수 없습니다.", this);
                return;
            }

            _isStarting = true;
            _menu.SetEnabled(false);
            _tutorialConfirm.SetEnabled(false);
            ScreenFader.LoadScene(sceneName);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
