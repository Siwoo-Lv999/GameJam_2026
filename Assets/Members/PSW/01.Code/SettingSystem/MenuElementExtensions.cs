using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.SettingSystem
{
    /// <summary>타이틀과 설정 창이 같이 쓰는 메뉴 선택 처리</summary>
    public static class MenuElementExtensions
    {
        /// <summary>마우스와 키보드가 서로 다른 버튼을 가리키지 않게 올린 버튼을 선택한다.</summary>
        public static void FocusOnHover(this Button button) =>
            button.RegisterCallback<PointerEnterEvent>(_ => button.Focus());

        /// <summary>마우스나 키보드로 누르면 sound가 난다.</summary>
        public static void PlayOnClick(this Button button, SoundClipSO sound) => button.clicked += () => Play(sound);

        /// <summary>켜거나 끄면 sound가 난다.</summary>
        public static void PlayOnChange(this Toggle toggle, SoundClipSO sound) =>
            toggle.RegisterValueChangedCallback(_ => Play(sound));

        private static void Play(SoundClipSO sound)
        {
            if (ServiceLocator.TryGet(out SoundManager manager)) manager.Play(sound);
        }

        /// <summary>빈 곳을 눌러도 선택이 풀리지 않게 한다.</summary>
        public static void KeepFocusOnEmptyClick(this VisualElement root) =>
            root.RegisterCallback<PointerDownEvent>(e =>
            {
                for (var element = e.target as VisualElement; element != null; element = element.parent)
                    if (element.canGrabFocus) return;

                root.focusController.IgnoreEvent(e);
            }, TrickleDown.TrickleDown);

        /// <summary>root 안에서 지금 선택된 버튼을 누른다. 선택된 버튼이 없으면 아무 일도 없다.</summary>
        public static void SubmitFocused(this VisualElement root)
        {
            if (root.focusController?.focusedElement is not Button button || !root.Contains(button)) return;

            using NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }
    }
}
