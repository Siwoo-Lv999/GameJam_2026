using _LumenLib.PoolingSystem.Runtime;
using Members.KJS._01.Scripts.Modules;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>베면 터져서 체력을 채우는 포자를 내놓는 주머니. 터진 뒤에는 빈 껍질이 남는다.</summary>
    [RequireComponent(typeof(HealthModule), typeof(Collider2D))]
    public class SporePod : MonoBehaviour
    {
        private const float BreatheSpeed = 2.2f;
        private const float BreatheAmount = 0.03f;

        [Tooltip("밑동이 기준점인 그림")]
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite huskSprite;
        [Tooltip("터지기 전에만 켜는 빛")]
        [SerializeField] private GameObject glow;

        [Header("Drop")]
        [SerializeField] private HealthDrop dropPrefab;
        [Tooltip("나오는 포자 수. 하나가 체력 1이다")]
        [SerializeField, Min(1)] private int dropCount = 2;
        [Tooltip("포자가 튀어나오는 높이")]
        [SerializeField] private float dropHeight = 0.8f;
        [SerializeField] private Color burstColor = new(1f, 0.5f, 0.6f);

        private HealthModule _health;
        private float _phase;

        private void Awake()
        {
            _phase = transform.position.x;
            _health = GetComponent<HealthModule>();
            _health.OnDead += Burst;
        }

        private void OnDestroy() => _health.OnDead -= Burst;

        // 숨 쉬듯 부풀었다 줄어든다
        private void Update()
        {
            if (_health.IsDead || !body.isVisible) return;
            float breath = Mathf.Sin(Time.time * BreatheSpeed + _phase) * BreatheAmount;
            body.transform.localScale = new Vector3(1f + breath, 1f - breath, 1f);
        }

        private void Burst()
        {
            GetComponent<Collider2D>().enabled = false;
            glow.SetActive(false);
            body.sprite = huskSprite;
            body.transform.localScale = Vector3.one;

            Vector2 center = (Vector2)transform.position + Vector2.up * dropHeight;
            CombatParticles.Instance.Splash(center, Vector2.up, burstColor, 20);
            CombatParticles.Instance.Pulse(center, burstColor, 2.4f);

            for (int i = 0; i < dropCount; i++)
            {
                // 부채꼴로 고르게 퍼뜨린다
                float side = dropCount == 1 ? 0f : Mathf.Lerp(-1f, 1f, i / (dropCount - 1f));
                HealthDrop drop = PoolManager.Spawn(dropPrefab, center, Quaternion.identity);
                drop.Launch(new Vector2(side * 2.6f, 4f));
            }
        }
    }
}
