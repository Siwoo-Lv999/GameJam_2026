using System.Collections;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>베어서 없애는 덩굴 뿌리. 맞으면 움찔하고, 체력이 다하면 빛이 꺼지며 시든다.</summary>
    [RequireComponent(typeof(HealthModule), typeof(Collider2D))]
    public class VineRoot : SealTarget
    {
        private const float ShakeTime = 0.18f;
        private const float WitherTime = 0.9f;

        [SerializeField] private SpriteRenderer bulb;
        [SerializeField] private LineRenderer[] vines;
        [Tooltip("살아 있을 때만 켜는 빛")]
        [SerializeField] private GameObject glow;
        [SerializeField] private Color witheredColor = new(0.2f, 0.16f, 0.12f);
        [Tooltip("시들었을 때의 크기 배율")]
        [SerializeField] private Vector2 witheredScale = new(1.05f, 0.55f);

        private HealthModule _health;
        private Coroutine _shake;

        private void Awake()
        {
            _health = GetComponent<HealthModule>();
            _health.OnDamage += HandleDamage;
            _health.OnDead += Break;
        }

        private void OnDestroy()
        {
            _health.OnDamage -= HandleDamage;
            _health.OnDead -= Break;
        }

        private void HandleDamage()
        {
            if (_shake != null) StopCoroutine(_shake);
            _shake = StartCoroutine(Shake());
        }

        private IEnumerator Shake()
        {
            for (float time = 0f; time < ShakeTime; time += Time.deltaTime)
            {
                float power = 1f - time / ShakeTime;
                bulb.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 70f) * 9f * power);
                yield return null;
            }

            bulb.transform.localRotation = Quaternion.identity;
        }

        protected override void ShowBroken(bool isInstant)
        {
            GetComponent<Collider2D>().enabled = false;
            glow.SetActive(false);

            if (isInstant) SetWithered(bulb.color, vines[0].startColor, 1f);
            else StartCoroutine(Wither());
        }

        private IEnumerator Wither()
        {
            Color bulbColor = bulb.color;
            Color vineColor = vines[0].startColor;
            for (float time = 0f; time < WitherTime; time += Time.deltaTime)
            {
                SetWithered(bulbColor, vineColor, Mathf.SmoothStep(0f, 1f, time / WitherTime));
                yield return null;
            }

            SetWithered(bulbColor, vineColor, 1f);
        }

        private void SetWithered(Color bulbColor, Color vineColor, float amount)
        {
            bulb.color = Color.Lerp(bulbColor, witheredColor, amount);
            bulb.transform.localScale = Vector3.Lerp(Vector3.one, new Vector3(witheredScale.x, witheredScale.y, 1f), amount);
            foreach (LineRenderer vine in vines)
                vine.startColor = vine.endColor = Color.Lerp(vineColor, witheredColor, amount);
        }
    }
}
