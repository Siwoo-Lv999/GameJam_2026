using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopButtonUI : MonoBehaviour
{
    [SerializeField] private ShopSystem shopSystem;
    [SerializeField] private PlayerWallet wallet;
    [SerializeField] private int itemIndex = 0;
    [SerializeField] private Button buyButton;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private TMP_Text goldText;

    private void Awake()
    {
        if (shopSystem == null)
        {
            shopSystem = FindFirstObjectByType<ShopSystem>();
        }

        if (wallet == null)
        {
            wallet = FindFirstObjectByType<PlayerWallet>();
        }

        if (buyButton == null)
        {
            buyButton = GetComponent<Button>();
        }
    }

    private void OnEnable()
    {
        BindEvents();
        RefreshUI();
    }

    private void OnDisable()
    {
        UnbindEvents();
    }

    public void Setup(ShopSystem system, PlayerWallet targetWallet, int index, TMP_Text sharedGoldText = null)
    {
        UnbindEvents();
        shopSystem = system;
        wallet = targetWallet;
        itemIndex = index;
        if (sharedGoldText != null)
        {
            goldText = sharedGoldText;
        }
        BindEvents();
        RefreshUI();
    }

    private void BindEvents()
    {
        UnbindEvents();

        if (buyButton != null)
        {
            buyButton.onClick.AddListener(HandleBuyClick);
        }

        if (wallet != null)
        {
            wallet.OnGoldChanged += HandleGoldChanged;
        }

        if (shopSystem != null)
        {
            shopSystem.OnItemPurchased += HandleItemPurchased;
        }
    }

    private void UnbindEvents()
    {
        if (buyButton != null)
        {
            buyButton.onClick.RemoveListener(HandleBuyClick);
        }

        if (wallet != null)
        {
            wallet.OnGoldChanged -= HandleGoldChanged;
        }

        if (shopSystem != null)
        {
            shopSystem.OnItemPurchased -= HandleItemPurchased;
        }
    }

    private void HandleBuyClick()
    {
        if (shopSystem == null) return;
        shopSystem.TryBuyItem(itemIndex);
        RefreshUI();
    }

    private void HandleGoldChanged(int _)
    {
        RefreshUI();
    }

    private void HandleItemPurchased(ShopItemData _)
    {
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (goldText != null && wallet != null)
        {
            goldText.text = $"Gold: {wallet.Gold}";
        }

        if (shopSystem == null || itemIndex < 0 || itemIndex >= shopSystem.Items.Count)
        {
            if (buyButton != null) buyButton.interactable = false;
            return;
        }

        ShopItemData item = shopSystem.Items[itemIndex];
        if (item == null)
        {
            if (buyButton != null) buyButton.interactable = false;
            return;
        }

        if (iconImage != null)
        {
            iconImage.sprite = item.icon;
            iconImage.enabled = item.icon != null;
        }

        int count = shopSystem.GetPurchaseCount(item);
        bool canAfford = wallet != null && wallet.CanAfford(item.price);

        if (titleText != null)
        {
            titleText.text = count > 0 ? $"{item.itemName} x{count}" : item.itemName;
        }

        if (priceText != null)
        {
            priceText.text = $"{item.price} C";
        }

        if (buyButton != null)
        {
            buyButton.interactable = canAfford;
        }
    }
}