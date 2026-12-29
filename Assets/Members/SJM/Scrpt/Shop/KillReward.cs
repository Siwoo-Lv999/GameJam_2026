using _LumenLib.PoolingSystem.Runtime;
using Members.KJS._01.Scripts;
using Members.PSW._01.Code.BossSystem;
using UnityEngine;

/// <summary>적이나 보스가 죽으면 골드를 여러 개로 나눠 사방에 떨군다. 적이 주는 골드는 EnemyInfoSo에서 정한다.</summary>
[RequireComponent(typeof(PlayerWallet))]
public class KillReward : MonoBehaviour
{
    [SerializeField] private GoldDrop dropPrefab;

    [Header("Enemy")]
    [Tooltip("떨구는 개수 (최소, 최대)")]
    [SerializeField] private Vector2Int enemyDropCount = new(3, 6);
    [Tooltip("퍼지는 속도 (최소, 최대)")]
    [SerializeField] private Vector2 enemySpreadSpeed = new(5f, 10f);

    [Header("Boss")]
    [Tooltip("보스 하나를 잡으면 얻는 골드")]
    [SerializeField, Min(0)] private int bossGold = 200;
    [SerializeField, Min(1)] private int bossDropCount = 20;
    [SerializeField] private Vector2 bossSpreadSpeed = new(8f, 20f);

    private PlayerWallet _wallet;

    private void Awake()
    {
        _wallet = GetComponent<PlayerWallet>();
        Enemy.OnAnyEnemyDead += HandleEnemyDead;
        Boss.OnAnyDefeated += HandleBossDefeated;
    }

    private void OnDestroy()
    {
        Enemy.OnAnyEnemyDead -= HandleEnemyDead;
        Boss.OnAnyDefeated -= HandleBossDefeated;
    }

    private void HandleEnemyDead(Enemy enemy) =>
        Drop(enemy.transform.position, enemy.Info.gold, Random.Range(enemyDropCount.x, enemyDropCount.y + 1), enemySpreadSpeed);

    private void HandleBossDefeated(Vector2 position) => Drop(position, bossGold, bossDropCount, bossSpreadSpeed);

    // gold를 count개로 고르게 나누고, 한쪽으로 쏠리지 않게 둘레를 나눠 가며 흩뿌린다
    private void Drop(Vector2 position, int gold, int count, Vector2 spreadSpeed)
    {
        count = Mathf.Min(count, gold);
        float startAngle = Random.Range(0f, 360f);

        for (int i = 0; i < count; i++)
        {
            int amount = gold / count + (i < gold % count ? 1 : 0);
            float angle = startAngle + (i + Random.Range(-0.35f, 0.35f)) * 360f / count;
            Vector2 velocity = Quaternion.Euler(0f, 0f, angle) * Vector2.right * Random.Range(spreadSpeed.x, spreadSpeed.y);

            PoolManager.Spawn(dropPrefab, position, Quaternion.identity).Launch(_wallet, amount, velocity);
        }
    }
}
