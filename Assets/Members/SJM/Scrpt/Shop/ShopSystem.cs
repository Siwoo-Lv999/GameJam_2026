using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>파는 물건과 구매 규칙. 골드는 PlayerWallet, 산 강화는 PlayerUpgrades가 갖고 화면은 ShopScreen이 맡는다.</summary>
public class ShopSystem : MonoBehaviour
{
    [Tooltip("비워 두면 말을 건 플레이어의 지갑을 쓴다")]
    [SerializeField] private PlayerWallet wallet;
    [SerializeField] private List<ShopItemData> items = new List<ShopItemData>();

    private PlayerUpgrades _upgrades;

    public IReadOnlyList<ShopItemData> Items => items;
    public int Gold => wallet != null ? wallet.Gold : 0;
    public event Action<ShopItemData> OnItemPurchased;

    /// <summary>물건을 살 플레이어를 정한다.</summary>
    public void SetCustomer(PlayerWallet customerWallet, PlayerUpgrades upgrades)
    {
        wallet = customerWallet;
        _upgrades = upgrades;
    }

    public int GetPurchaseCount(ShopItemData item) =>
        item != null && _upgrades != null ? _upgrades.GetCount(item) : 0;

    public bool IsSoldOut(ShopItemData item) => item.maxCount > 0 && GetPurchaseCount(item) >= item.maxCount;

    public bool CanBuy(ShopItemData item) =>
        item != null && wallet != null && _upgrades != null && !IsSoldOut(item) && wallet.CanAfford(item.price);

    public bool TryBuyItem(int index) => index >= 0 && index < items.Count && TryBuyItem(items[index]);

    public bool TryBuyItem(ShopItemData item)
    {
        if (!CanBuy(item) || !wallet.SpendGold(item.price)) return false;

        _upgrades.Add(item);
        OnItemPurchased?.Invoke(item);
        return true;
    }
}
