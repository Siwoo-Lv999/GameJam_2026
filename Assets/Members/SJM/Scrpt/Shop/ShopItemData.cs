using UnityEngine;

[CreateAssetMenu(fileName = "ShopItemData", menuName = "Shop/Item Data")]
public class ShopItemData : ScriptableObject
{
    public enum ItemEffectType
    {
        HookRangeUp,
        MoveSpeedUp,
        JumpForceUp
    }

    public string itemId = "test_hook_range";
    public string itemName = "Test Hook Extender";
    public int price = 100;
    public Sprite icon;
    public ItemEffectType effectType = ItemEffectType.HookRangeUp;
    public float effectValue = 4f;
    public bool oneTimePurchase = false;
}