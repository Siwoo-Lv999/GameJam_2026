using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.ScreenSystem
{
    /// <summary>
    /// 씬이 시작되면 검은 화면에서 서서히 밝아진다. ScreenFader 프리팹을 씬에 놓기만 하면 된다.
    /// LoadScene으로 씬을 옮기면 화면이 어두워지고 BGM이 줄어든 뒤에 넘어간다.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class ScreenFader : MonoBehaviour
    {
        // 씬을 막 불러온 프레임은 길어서, 그대로 더하면 밝아지는 과정이 건너뛰어진다
        private const float MaxDeltaTime = 1f / 30f;

        [Tooltip("시작할 때 밝아지는 시간")]
        [SerializeField] private float fadeInTime = 1.2f;
        [Tooltip("다른 씬으로 갈 때 어두워지는 시간")]
        [SerializeField] private float fadeOutTime = 0.8f;

        private static ScreenFader _current;

        private VisualElement _cover;
        private float _darkness = 1f;
        private string _nextScene;

        /// <summary>화면을 어둡게 한 뒤 씬을 연다. 씬에 ScreenFader가 없으면 바로 연다.</summary>
        public static void LoadScene(string sceneName)
        {
            if (_current == null)
            {
                SceneManager.LoadScene(sceneName);
                return;
            }

            if (_current._nextScene != null) return;

            _current._nextScene = sceneName;
            // 어두워지는 동안 다른 버튼을 누르지 못하게 막는다
            _current._cover.pickingMode = PickingMode.Position;
            if (ServiceLocator.TryGet(out SoundManager sound)) sound.FadeOutBGM(_current.fadeOutTime);
        }

        private void OnEnable()
        {
            _current = this;

            // 에디터에서 게임 뷰를 가리지 않게 플레이할 때만 만든다
            _cover = new VisualElement { pickingMode = PickingMode.Ignore };
            _cover.style.position = Position.Absolute;
            _cover.style.left = _cover.style.top = _cover.style.right = _cover.style.bottom = 0f;
            _cover.style.backgroundColor = Color.black;
            _cover.style.opacity = _darkness;
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.style.position = Position.Absolute;
            root.style.left = root.style.top = root.style.right = root.style.bottom = 0f;
            root.pickingMode = PickingMode.Ignore;
            root.Add(_cover);
        }

        private void OnDisable()
        {
            if (_current == this) _current = null;
        }

        // 설정 창이 게임을 멈춘 동안에도 움직이도록 멈춘 시간의 영향을 받지 않는다
        private void Update()
        {
            bool isLeaving = _nextScene != null;
            float target = isLeaving ? 1f : 0f;
            if (Mathf.Approximately(_darkness, target))
            {
                if (isLeaving) SceneManager.LoadScene(_nextScene);
                return;
            }

            float step = Mathf.Min(Time.unscaledDeltaTime, MaxDeltaTime) / (isLeaving ? fadeOutTime : fadeInTime);
            _darkness = Mathf.MoveTowards(_darkness, target, step);
            _cover.style.opacity = _darkness;
        }
    }
}
