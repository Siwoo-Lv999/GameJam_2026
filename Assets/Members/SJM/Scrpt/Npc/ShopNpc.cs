using System.Collections.Generic;
using Members.PSW._01.Code.MapSystem;
using UnityEngine;

/// <summary>대화에 상점 선택지가 있는 NPC. 보스를 잡을 때마다 물건이 하나씩 늘어난다. 씬을 옮기지 않고 창만 연다.</summary>
public class ShopNpc : Npc
{
    [Header("Shop")]
    [SerializeField] private ShopSystem shop;
    [SerializeField] private ShopScreen screen;
    [SerializeField] private string shopText = "상점";
    [Tooltip("잡은 보스가 없을 때 상점을 고르면 하는 말")]
    [SerializeField, TextArea] private string noStockLine = "아직 들어온 물건이 없어. 나중에 다시 와.";
    [Tooltip("상점 창을 열 때 하는 말")]
    [SerializeField, TextArea] private string shopLine = "천천히 골라 봐.";

    private MapGenerator _map;

    private void Start() => _map = FindFirstObjectByType<MapGenerator>();

    protected override void AddChoices(List<DialogueChoice> choices) =>
        choices.Add(new DialogueChoice(shopText, HandleShopSelected));

    private void HandleShopSelected()
    {
        if (_map == null || _map.BossesCleared == 0)
        {
            Dialogue.Say(noStockLine);
            return;
        }

        if (!Player.TryGetComponent(out PlayerWallet wallet) || !Player.TryGetComponent(out PlayerUpgrades upgrades))
        {
            Debug.LogError($"{Player.name}에 PlayerWallet이나 PlayerUpgrades가 없어 상점을 열 수 없습니다.", Player);
            Dialogue.Close();
            return;
        }

        shop.SetCustomer(wallet, upgrades);
        shop.SetStock(_map.BossesCleared);
        Dialogue.Close();
        screen.Open(shop, Player.Input, NpcName, shopLine);
    }
}
