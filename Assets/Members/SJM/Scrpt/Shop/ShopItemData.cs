using UnityEngine;

[CreateAssetMenu(fileName = "ShopItemData", menuName = "Shop/Item Data")]
public class ShopItemData : ScriptableObject
{
    // 저장 파일에 번호로 들어가므로 순서를 바꾸지 말고 뒤에만 더한다
    public enum ItemEffectType
    {
        HookRangeUp,
        MoveSpeedUp,
        JumpForceUp,
        MaxHealthUp,
        /// <summary>이제 쓰지 않는다. 예전 저장 파일의 번호가 밀리지 않게 남겨 둔다</summary>
        AirJumpUp,
        AttackUp,
        CriticalChanceUp
    }

    [Tooltip("산 횟수를 세고 저장하는 이름. 아이템마다 달라야 한다")]
    public string itemId = "hook_range";
    public string itemName = "아이템";
    [TextArea] public string description;
    [Min(0)] public int price = 100;
    public Sprite icon;
    public ItemEffectType effectType = ItemEffectType.HookRangeUp;
    public float effectValue = 4f;
    [Tooltip("살 수 있는 횟수. 0이면 제한이 없다")]
    [Min(0)] public int maxCount = 1;
}
