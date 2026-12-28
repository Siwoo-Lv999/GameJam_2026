using System;
using System.Collections.Generic;
using UnityEngine;

public class ShopSystem : MonoBehaviour
{
    [SerializeField] private PlayerWallet wallet;
    [SerializeField] private GrappleHook2D targetGrappleHook;
    [SerializeField] private PlayerMove targetPlayerMove;
    [SerializeField] private List<ShopItemData> items = new List<ShopItemData>();

    private readonly Dictionary<string, int> purchaseCounts = new Dictionary<string, int>();

    public IReadOnlyList<ShopItemData> Items => items;
    public event Action<ShopItemData> OnItemPurchased;

    private void Awake()
    {
        if (wallet == null)
        {
            wallet = FindFirstObjectByType<PlayerWallet>();
        }

        if (targetGrappleHook == null)
        {
            targetGrappleHook = FindFirstObjectByType<GrappleHook2D>();
        }

        if (targetPlayerMove == null)
        {
            targetPlayerMove = FindFirstObjectByType<PlayerMove>();
        }
    }

    public int GetPurchaseCount(ShopItemData item)
    {
        if (item == null) return 0;
        return purchaseCounts.TryGetValue(item.itemId, out int count) ? count : 0;
    }

    public bool TryBuyItem(int index)
    {
        if (index < 0 || index >= items.Count) return false;
        return TryBuyItem(items[index]);
    }

    public bool TryBuyItem(ShopItemData item)
    {
        if (item == null || wallet == null) return false;
        if (!wallet.SpendGold(item.price)) return false;

        int nextCount = GetPurchaseCount(item) + 1;
        purchaseCounts[item.itemId] = nextCount;
        ApplyEffect(item);
        OnItemPurchased?.Invoke(item);
        return true;
    }

    private void ApplyEffect(ShopItemData item)
    {
        switch (item.effectType)
        {
            case ShopItemData.ItemEffectType.HookRangeUp:
                if (targetGrappleHook != null)
                {
                    targetGrappleHook.maxDistance += item.effectValue;
                }
                break;

            case ShopItemData.ItemEffectType.MoveSpeedUp:
                if (targetPlayerMove != null)
                {
                    targetPlayerMove.moveSpeed += item.effectValue;
                }
                break;

            case ShopItemData.ItemEffectType.JumpForceUp:
                if (targetPlayerMove != null)
                {
                    targetPlayerMove.jumpForce += item.effectValue;
                }
                break;
        }
    }
}