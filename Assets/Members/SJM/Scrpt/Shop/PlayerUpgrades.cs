using System;
using System.Collections.Generic;
using Members.PSW._01.Code.CombatSystem;
using Members.PSW._01.Code.PlayerSystem.Modules;
using UnityEngine;

/// <summary>산 강화 하나. 아이템 에셋 없이도 되살릴 수 있게 효과를 같이 저장한다.</summary>
[Serializable]
public class PurchasedUpgrade
{
    public string itemId;
    public int count;
    public ShopItemData.ItemEffectType effectType;
    /// <summary>지금까지 산 효과를 모두 더한 값</summary>
    public float totalValue;
}

/// <summary>플레이어가 산 강화를 기억하고 능력치에 적용한다. 저장은 MapGenerator가 맡는다.</summary>
public class PlayerUpgrades : MonoBehaviour
{
    private readonly List<PurchasedUpgrade> _purchased = new();

    public IReadOnlyList<PurchasedUpgrade> Purchased => _purchased;
    public event Action OnChanged;

    public int GetCount(ShopItemData item) => _purchased.Find(other => other.itemId == item.itemId)?.count ?? 0;

    public void Add(ShopItemData item)
    {
        PurchasedUpgrade upgrade = _purchased.Find(other => other.itemId == item.itemId);
        if (upgrade == null)
        {
            upgrade = new PurchasedUpgrade { itemId = item.itemId, effectType = item.effectType };
            _purchased.Add(upgrade);
        }

        upgrade.count++;
        upgrade.totalValue += item.effectValue;
        Apply(item.effectType, item.effectValue);
        OnChanged?.Invoke();
    }

    /// <summary>저장된 강화를 다시 적용한다. 씬이 시작될 때 한 번만 부른다. 이벤트는 부르지 않는다.</summary>
    public void Restore(IEnumerable<PurchasedUpgrade> saved)
    {
        foreach (PurchasedUpgrade upgrade in saved)
        {
            _purchased.Add(upgrade);
            Apply(upgrade.effectType, upgrade.totalValue);
        }
    }

    // 복원은 플레이어의 Awake보다 먼저 불리므로 GetModule 대신 컴포넌트를 직접 찾는다
    private void Apply(ShopItemData.ItemEffectType type, float value)
    {
        switch (type)
        {
            case ShopItemData.ItemEffectType.HookRangeUp:
                GetComponentInChildren<GrappleHookModule>(true).AddRange(value);
                break;
            case ShopItemData.ItemEffectType.MoveSpeedUp:
                GetComponentInChildren<PlayerMover>(true).AddMoveSpeed(value);
                break;
            case ShopItemData.ItemEffectType.JumpForceUp:
                GetComponentInChildren<PlayerMover>(true).AddJumpPower(value);
                break;
            case ShopItemData.ItemEffectType.MaxHealthUp:
                GetComponent<HealthModule>().IncreaseMaxHealth(Mathf.RoundToInt(value));
                break;
            case ShopItemData.ItemEffectType.AttackUp:
                GetComponentInChildren<PlayerAttack>(true).AddDamage(Mathf.RoundToInt(value));
                break;
            case ShopItemData.ItemEffectType.CriticalChanceUp:
                GetComponentInChildren<PlayerAttack>(true).AddCriticalChance(value);
                break;
        }
    }
}
