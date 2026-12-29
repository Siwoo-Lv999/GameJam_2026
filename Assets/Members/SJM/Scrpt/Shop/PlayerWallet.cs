using System;
using UnityEngine;

/// <summary>플레이어가 가진 골드. 저장은 MapGenerator가 맡는다.</summary>
public class PlayerWallet : MonoBehaviour
{
    [Tooltip("저장이 없을 때 처음 갖는 골드")]
    [SerializeField] private int gold = 200;

    public int Gold => gold;
    public event Action<int> OnGoldChanged;

    public bool CanAfford(int amount) => amount >= 0 && gold >= amount;

    public bool SpendGold(int amount)
    {
        if (!CanAfford(amount)) return false;
        SetGold(gold - amount);
        return true;
    }

    public void AddGold(int amount)
    {
        if (amount > 0) SetGold(gold + amount);
    }

    /// <summary>저장된 골드로 되돌린다. 이벤트는 부르지 않는다.</summary>
    public void Restore(int savedGold) => gold = Mathf.Max(0, savedGold);

    private void SetGold(int value)
    {
        gold = value;
        OnGoldChanged?.Invoke(gold);
    }
}
