using System.Collections.Generic;
using _LumenLib.SoundSystem.Runtime;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.SettingSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// <summary>게임 화면 위에 뜨는 상점 창. 열려 있는 동안 플레이어 입력만 막고 게임은 계속된다. 물건은 클릭이나 F로 산다. 오른쪽 위 X 버튼이나 Esc로 닫는다.</summary>
// Esc로 닫는 프레임에 설정 창이 같이 열리지 않도록 설정 창보다 나중에 처리한다
[DefaultExecutionOrder(10)]
[RequireComponent(typeof(UIDocument))]
public class ShopScreen : MonoBehaviour
{
    private const string HiddenClass = "hidden";
    private const string DisabledClass = "item--disabled";

    private class Row
    {
        public ShopItemData item;
        public Button button;
        public Label count;
        public Label price;
    }

    [SerializeField] private string thanks = "잘 골랐어. 고마워!";
    [SerializeField] private string notEnough = "세포가 모자라는데.";
    [SerializeField] private string soldOut = "그건 이제 다 팔렸어.";

    [SerializeField] private SoundClipSO clickSound;

    public static bool IsOpen { get; private set; }

    private readonly List<Row> _rows = new();
    private VisualElement _window;
    private VisualElement _list;
    private Label _name;
    private Label _line;
    private Label _gold;
    private Button _closeButton;
    private ShopSystem _shop;
    private PlayerInputSO _input;
    private bool _isShown;

    private void OnEnable()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        _window = root.Q("window");
        _list = root.Q("items");
        _name = root.Q<Label>("npc-name");
        _line = root.Q<Label>("line");
        _gold = root.Q<Label>("gold");
        _closeButton = root.Q<Button>("close-button");
        _closeButton.clicked += Close;
        _closeButton.FocusOnHover();
        _closeButton.PlayOnClick(clickSound);
        root.KeepFocusOnEmptyClick();
        _window.AddToClassList(HiddenClass);
    }

    private void OnDisable() => Close();

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (!_isShown || keyboard == null) return;

        if (keyboard.escapeKey.wasPressedThisFrame) Close();
        else if (keyboard.fKey.wasPressedThisFrame) _window.SubmitFocused();
    }

    public void Open(ShopSystem shop, PlayerInputSO input, string npcName, string greeting)
    {
        if (IsOpen) return;

        IsOpen = _isShown = true;
        _shop = shop;
        _input = input;
        _input.SetDisable();

        _name.text = npcName;
        _line.text = greeting;
        CreateRows();
        Refresh();
        _window.RemoveFromClassList(HiddenClass);

        Button first = _rows.Count > 0 ? _rows[0].button : _closeButton;
        _window.schedule.Execute(() => first.Focus());
    }

    public void Close()
    {
        if (!_isShown) return;

        IsOpen = _isShown = false;
        _window.AddToClassList(HiddenClass);
        _input.SetEnable();
    }

    private void CreateRows()
    {
        _list.Clear();
        _rows.Clear();
        foreach (ShopItemData item in _shop.Items)
            if (item != null) _rows.Add(CreateRow(item));
    }

    private Row CreateRow(ShopItemData item)
    {
        Row row = new() { item = item, button = new Button() };
        row.button.AddToClassList("item");
        row.button.clicked += () => Buy(item);
        row.button.FocusOnHover();
        row.button.PlayOnClick(clickSound);

        VisualElement icon = new() { pickingMode = PickingMode.Ignore };
        icon.AddToClassList("item__icon");
        icon.style.backgroundImage = new StyleBackground(item.icon);
        row.button.Add(icon);

        VisualElement texts = new() { pickingMode = PickingMode.Ignore };
        texts.AddToClassList("item__texts");
        texts.Add(CreateLabel(item.itemName, "item__name"));
        texts.Add(CreateLabel(item.description, "item__description"));
        row.button.Add(texts);

        row.count = CreateLabel(string.Empty, "item__count");
        row.price = CreateLabel(string.Empty, "item__price");
        row.button.Add(row.count);
        row.button.Add(row.price);
        _list.Add(row.button);
        return row;
    }

    private static Label CreateLabel(string text, string className)
    {
        Label label = new(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(className);
        return label;
    }

    private void Buy(ShopItemData item)
    {
        if (_shop.TryBuyItem(item)) _line.text = thanks;
        else _line.text = _shop.IsSoldOut(item) ? soldOut : notEnough;
        Refresh();
    }

    private void Refresh()
    {
        _gold.text = $"{_shop.Gold} C";
        foreach (Row row in _rows)
        {
            int count = _shop.GetPurchaseCount(row.item);
            row.count.text = row.item.maxCount > 0 ? $"{count} / {row.item.maxCount}" : $"x{count}";
            row.price.text = _shop.IsSoldOut(row.item) ? "품절" : $"{row.item.price} C";
            // 꺼 버리면 키보드 선택이 사라져서 흐리게만 한다
            row.button.EnableInClassList(DisabledClass, !_shop.CanBuy(row.item));
        }
    }
}
