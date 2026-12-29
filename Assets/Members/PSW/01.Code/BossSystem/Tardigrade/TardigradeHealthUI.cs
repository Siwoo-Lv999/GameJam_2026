using _LumenLib.ModuleSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    /// <summary>
    /// 물곰 체력바. 뒤집히기까지 얼마나 때렸는지를 기포로 함께 보여 준다.
    /// 기포가 모두 켜져 있는 동안에만 체력이 줄어든다.
    /// </summary>
    public class TardigradeHealthUI : BossHealthUI
    {
        private const string MarkClass = "mark";
        private const string MarkOnClass = "mark--on";

        [Header("Flip")]
        [Tooltip("기포 수. 물곰이 뒤집히는 데 필요한 횟수와 맞추면 한 대에 하나씩 켜진다")]
        [SerializeField, Min(1)] private int markCount = 16;

        private TardigradeHealthModule _tardigrade;
        private StaggerModule _stagger;
        private VisualElement _marks;
        private bool _wasOpen;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _tardigrade = owner.GetComponent<TardigradeHealthModule>();
            _stagger = owner.GetModule<StaggerModule>();
            _stagger.OnChanged += ShowProgress;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_stagger != null)
                _stagger.OnChanged -= ShowProgress;
        }

        protected override void OnCreated(VisualElement root)
        {
            _marks = root.Q("marks");
            for (int i = 0; i < markCount; i++)
            {
                VisualElement mark = new() { pickingMode = PickingMode.Ignore };
                mark.AddToClassList(MarkClass);
                _marks.Add(mark);
            }
        }

        // 다시 일어나면 처음부터 센다
        private void LateUpdate()
        {
            if (_wasOpen == _tardigrade.IsOpen) return;

            _wasOpen = _tardigrade.IsOpen;
            ShowProgress(_wasOpen ? 1f : 0f);
        }

        private void ShowProgress(float progress)
        {
            if (_marks == null) return;

            int count = Mathf.RoundToInt(progress * markCount);
            for (int i = 0; i < _marks.childCount; i++)
                _marks[i].EnableInClassList(MarkOnClass, i < count);
        }
    }
}
