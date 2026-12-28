using System;
using UnityEngine;

public class PlayerWallet : MonoBehaviour
{
    [SerializeField] private int gold = 200;

    public int Gold => gold;
    public event Action<int> OnGoldChanged;

    public bool CanAfford(int amount)
    {
        return amount >= 0 && gold >= amount;
    }
    private void Awake()
    {
        Debug.Log($"Wallet Awake id={GetInstanceID()} name={gameObject.name} gold={gold}");
    }
    public bool SpendGold(int amount)
    {
        if (!CanAfford(amount)) return false;
        gold -= amount;
        OnGoldChanged?.Invoke(gold);
        return true;
    }

    public void AddGold(int amount)
    {
        if (amount <= 0) return;
        gold += amount;
        OnGoldChanged?.Invoke(gold);
    }
}