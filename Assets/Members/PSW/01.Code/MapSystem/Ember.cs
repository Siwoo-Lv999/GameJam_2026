using Members.KJS._01.Scripts.Modules;
using Members.PSW._01.Code.CombatSystem;
using Members.PSW._01.Code.PlayerSystem;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>플레이어를 따라다니는 불씨. 시간이 지날수록 작아지고, 다 타거나 플레이어가 맞으면 꺼진다.</summary>
    public class Ember : MonoBehaviour
    {
        // 꺼지기 전에 이만큼 남았을 때부터 깜빡인다
        private const float WarnTime = 6f;

        [SerializeField] private SpriteRenderer flame;
        [SerializeField] private Light2D glow;
        [Tooltip("불씨가 타는 시간(초)")]
        [SerializeField] private float burnTime = 35f;
        [SerializeField] private Vector2 offset = new(-0.9f, 1.3f);
        [SerializeField] private float followTime = 0.18f;
        [SerializeField] private Color smokeColor = new(0.35f, 0.3f, 0.3f);

        private HealthModule _health;
        private Transform _player;
        private Vector3 _position;
        private Vector3 _velocity;
        private float _left;
        private float _glowIntensity;

        private void Awake() => _glowIntensity = glow.intensity;

        /// <summary>불씨를 새로 붙인다. 이미 타고 있으면 처음 크기로 되살아난다.</summary>
        public void Light(PlayerController player)
        {
            _left = burnTime;
            if (_player != null) return;

            _player = player.transform;
            _position = transform.position;
            _health = player.GetComponent<HealthModule>();
            _health.OnDamage += PutOut;
        }

        /// <summary>화로에 옮겨 붙이고 사라진다.</summary>
        public void Use() => Destroy(gameObject);

        private void OnDestroy()
        {
            if (_health != null) _health.OnDamage -= PutOut;
        }

        private void PutOut()
        {
            CombatParticles.Instance.Splash(transform.position, Vector2.up, smokeColor, 12);
            Destroy(gameObject);
        }

        // 플레이어의 자식이지만 좌우로 뒤집히지 않게 월드 위치로 따라간다
        private void LateUpdate()
        {
            _left -= Time.deltaTime;
            if (_left <= 0f)
            {
                PutOut();
                return;
            }

            _position = Vector3.SmoothDamp(_position, _player.position + (Vector3)offset, ref _velocity, followTime);
            transform.SetPositionAndRotation(_position, Quaternion.identity);

            float power = Mathf.Lerp(0.45f, 1f, _left / burnTime);
            if (_left < WarnTime) power *= 0.75f + 0.25f * Mathf.Sin(Time.time * 18f);
            flame.transform.localScale = new Vector3(power, power * (1f + 0.08f * Mathf.Sin(Time.time * 11f)), 1f);
            glow.intensity = _glowIntensity * power;
        }
    }
}
