using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ShopListUI : MonoBehaviour
{
    [SerializeField] private ShopSystem shopSystem;
    [SerializeField] private PlayerWallet wallet;
    [SerializeField] private Transform container;
    [SerializeField] private ShopButtonUI buttonPrefab;
    [SerializeField] private TMP_Text sharedGoldText;

    private readonly List<ShopButtonUI> spawnedButtons = new List<ShopButtonUI>();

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

        if (container == null)
        {
            container = transform;
        }
    }

    private void Start()
    {
        Rebuild();
    }

    public void Rebuild()
    {
        for (int i = 0; i < spawnedButtons.Count; i++)
        {
            if (spawnedButtons[i] != null)
            {
                Destroy(spawnedButtons[i].gameObject);
            }
        }
        spawnedButtons.Clear();

        if (shopSystem == null || buttonPrefab == null) return;

        for (int i = 0; i < shopSystem.Items.Count; i++)
        {
            ShopButtonUI entry = Instantiate(buttonPrefab, container);
            entry.Setup(shopSystem, wallet, i, sharedGoldText);
            spawnedButtons.Add(entry);
        }
    }
}