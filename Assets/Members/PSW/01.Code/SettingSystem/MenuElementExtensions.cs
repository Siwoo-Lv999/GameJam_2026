using UnityEngine.UIElements;

namespace Members.PSW._01.Code.SettingSystem
{
    /// <summary>타이틀과 설정 창이 같이 쓰는 메뉴 선택 처리</summary>
    public static class MenuElementExtensions
    {
        /// <summary>마우스와 키보드가 서로 다른 버튼을 가리키지 않게 올린 버튼을 선택한다.</summary>
        public static void FocusOnHover(this Button button) =>
            button.RegisterCallback<PointerEnterEvent>(_ => button.Focus());

        /// <summary>빈 곳을 눌러도 선택이 풀리지 않게 한다.</summary>
        public static void KeepFocusOnEmptyClick(this VisualElement root) =>
            root.RegisterCallback<PointerDownEvent>(e =>
            {
                for (var element = e.target as VisualElement; element != null; element = element.parent)
                    if (element.canGrabFocus) return;

                root.focusController.IgnoreEvent(e);
            }, TrickleDown.TrickleDown);
    }
}
