using _LumenLib.ModuleSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Members.PSW._01.Code.PlayerSystem.Modules
{
    /// <summary>체력 아래에 가진 골드를 보여 주고, 골드가 바뀌면 잠깐 커졌다 돌아온다.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class PlayerGoldUI : MonoModule
    {
        private const string PopClass = "gold--pop";
        private const long PopTime = 100;

        private PlayerWallet _wallet;
        private VisualElement _gold;
        private Label _amount;
        private IVisualElementScheduledItem _popEnd;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _wallet = owner.GetComponent<PlayerWallet>();
            _wallet.OnGoldChanged += HandleGoldChanged;
        }

        private void OnDestroy()
        {
            if (_wallet != null)
                _wallet.OnGoldChanged -= HandleGoldChanged;
        }

        private void Start()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            _gold = root.Q("gold");
            _amount = root.Q<Label>("gold-amount");
            _popEnd = _gold.schedule.Execute(() => _gold.RemoveFromClassList(PopClass));
            _popEnd.Pause();
            _amount.text = _wallet.Gold.ToString("N0");
        }

        private void HandleGoldChanged(int gold)
        {
            if (_amount == null) return;

            _amount.text = gold.ToString("N0");
            _gold.AddToClassList(PopClass);
            _popEnd.ExecuteLater(PopTime);
        }
    }
}
