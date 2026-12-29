using _LumenLib.ModuleSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>화면 왼쪽 위의 갈고리 그림을 남은 게이지만큼 아래에서부터 채운다.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class GrappleGaugeUI : MonoModule
    {
        private GrappleHookModule _hook;
        private VisualElement _fill;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _hook = owner.GetModule<GrappleHookModule>();
            _hook.OnChargeChanged += Refresh;
        }

        private void OnDestroy()
        {
            if (_hook != null)
                _hook.OnChargeChanged -= Refresh;
        }

        private void Start()
        {
            _fill = GetComponent<UIDocument>().rootVisualElement.Q("fill");
            Refresh();
        }

        private void Refresh()
        {
            if (_fill != null)
                _fill.style.height = Length.Percent(_hook.ChargeRatio * 100f);
        }
    }
}
