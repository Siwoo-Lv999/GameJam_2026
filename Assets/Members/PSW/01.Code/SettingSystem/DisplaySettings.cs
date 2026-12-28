using System.Collections.Generic;
using UnityEngine;

namespace Members.PSW._01.Code.SettingSystem
{
    /// <summary>
    /// 전체 화면과 창 해상도를 바꾸고 저장한다.
    /// 전체 화면에서는 항상 모니터 해상도를 쓰고, 창 해상도를 바꾸라는 요청은 무시한다.
    /// </summary>
    public class DisplaySettings
    {
        private const string FullscreenKey = "Fullscreen";
        private const string WidthKey = "WindowWidth";
        private const string HeightKey = "WindowHeight";

        private static readonly Vector2Int[] Candidates =
        {
            new(1280, 720), new(1366, 768), new(1600, 900), new(1920, 1080), new(2560, 1440), new(3840, 2160)
        };

        private readonly List<Vector2Int> _resolutions = new();
        private int _index;

        public bool IsFullscreen { get; private set; }
        public bool HasPrevious => !IsFullscreen && _index > 0;
        public bool HasNext => !IsFullscreen && _index < _resolutions.Count - 1;

        /// <summary>지금 화면에 적용되는 해상도</summary>
        public Vector2Int Resolution => IsFullscreen ? NativeResolution : _resolutions[_index];

        private static Vector2Int NativeResolution => new(Display.main.systemWidth, Display.main.systemHeight);

        public DisplaySettings()
        {
            // 모니터보다 큰 창은 고를 수 없게 한다
            Vector2Int native = NativeResolution;
            foreach (Vector2Int size in Candidates)
                if (size.x <= native.x && size.y <= native.y) _resolutions.Add(size);
            if (_resolutions.Count == 0) _resolutions.Add(native);

            Refresh();
        }

        /// <summary>Alt+Enter처럼 설정 창 밖에서 바뀐 화면 상태를 다시 읽는다.</summary>
        public void Refresh()
        {
            // 에디터의 게임 뷰는 전체 화면이 되지 않으므로 저장한 값으로 보여 준다
            IsFullscreen = Application.isEditor
                ? PlayerPrefs.GetInt(FullscreenKey, 1) == 1
                : Screen.fullScreen;

            _index = _resolutions.FindIndex(size =>
                size.x == PlayerPrefs.GetInt(WidthKey, 1280) && size.y == PlayerPrefs.GetInt(HeightKey, 720));
            if (_index < 0) _index = 0;
        }

        public void SetFullscreen(bool value)
        {
            if (IsFullscreen == value) return;

            IsFullscreen = value;
            PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
            Apply();
        }

        /// <summary>창 해상도를 step칸 옮긴다. 전체 화면이면 아무것도 하지 않는다.</summary>
        public void MoveResolution(int step)
        {
            if (IsFullscreen) return;

            int index = Mathf.Clamp(_index + step, 0, _resolutions.Count - 1);
            if (index == _index) return;

            _index = index;
            PlayerPrefs.SetInt(WidthKey, _resolutions[index].x);
            PlayerPrefs.SetInt(HeightKey, _resolutions[index].y);
            Apply();
        }

        private void Apply()
        {
            Vector2Int size = Resolution;
            Screen.SetResolution(size.x, size.y,
                IsFullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
