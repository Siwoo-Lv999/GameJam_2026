using System;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.States;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 포탈 방에 있는 양자 포탈. 플레이어가 방에 처음 들어오면 켜지고, 가까이에서 상호작용 키를 누르면 알린다.
    /// 어디로 갈지 고르고 옮기는 일은 PortalScreen이 한다.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class QuantumPortal : MonoBehaviour
    {
        [Tooltip("고리 안에서 도는 소용돌이")]
        [SerializeField] private SpriteRenderer swirl;
        [Tooltip("고리 둘레를 원자처럼 도는 전자")]
        [SerializeField] private SpriteRenderer[] electrons;
        [SerializeField] private Light2D glow;
        [Tooltip("가까이 가면 띄우는 키 안내")]
        [SerializeField] private GameObject prompt;

        [Header("Motion")]
        [SerializeField] private float spinSpeed = 70f;
        [SerializeField] private float electronSpeed = 2.2f;
        [SerializeField] private Vector2 orbitSize = new(2.1f, 0.6f);
        [Tooltip("아직 들르지 않은 포탈의 밝기")]
        [Range(0f, 1f)] [SerializeField] private float sleepingPower = 0.15f;
        [SerializeField] private float wakeTime = 1f;

        // 맵을 만들 때 정해져 씬에 저장된다
        [SerializeField, HideInInspector] private Color color = Color.white;
        [SerializeField, HideInInspector] private PlayerTrigger roomTrigger;

        public event Action OnVisited;
        /// <summary>포탈 앞에서 상호작용 키를 눌렀을 때</summary>
        public event Action<QuantumPortal, PlayerController> OnUsed;

        public bool IsVisited { get; private set; }
        public Color Color => color;

        private PlayerController _player;
        private float _power;
        private float _glowIntensity;
        private Vector3 _swirlScale;
        private float _angle;

        /// <summary>room은 들어오면 들른 것으로 치는 방의 범위</summary>
        public void Setup(Color portalColor, Rect room)
        {
            color = portalColor;
            swirl.color = color;
            glow.color = color;
            roomTrigger = PlayerTrigger.Create("Portal Room", transform, room);
        }

        private void Awake()
        {
            _glowIntensity = glow.intensity;
            _swirlScale = swirl.transform.localScale;
            _power = sleepingPower;
            prompt.SetActive(false);
            if (roomTrigger != null) roomTrigger.OnEntered += Visit;
        }

        /// <summary>저장에서 불러온, 전에 들른 포탈은 처음부터 켜 둔다.</summary>
        public void RestoreVisited()
        {
            IsVisited = true;
            _power = 1f;
        }

        private void Visit(GameObject _)
        {
            if (IsVisited) return;
            IsVisited = true;
            OnVisited?.Invoke();
        }

        private void Update()
        {
            _power = Mathf.MoveTowards(_power, IsVisited ? 1f : sleepingPower, Time.deltaTime / wakeTime);
            _angle += Time.deltaTime * _power;
            prompt.SetActive(_player != null && CanUse);

            swirl.transform.localRotation = Quaternion.Euler(0f, 0f, -_angle * spinSpeed);
            swirl.transform.localScale = _swirlScale * (1f + 0.04f * Mathf.Sin(Time.time * 3f) * _power);
            swirl.color = Color.Lerp(Color.black, color, 0.25f + 0.75f * _power);
            glow.intensity = _glowIntensity * _power * (0.9f + 0.1f * Mathf.Sin(Time.time * 5f));

            for (int i = 0; i < electrons.Length; i++)
                MoveElectron(electrons[i], i);
        }

        // 궤도마다 기울기를 달리해 원자 모양이 되게 한다. 앞으로 올 때는 고리보다 앞에 그린다
        private void MoveElectron(SpriteRenderer electron, int index)
        {
            float phase = _angle * electronSpeed + index * Mathf.PI * 2f / electrons.Length;
            float tilt = 180f / electrons.Length * index + 30f;
            Vector2 orbit = new(Mathf.Cos(phase) * orbitSize.x, Mathf.Sin(phase) * orbitSize.y);
            electron.transform.localPosition = swirl.transform.localPosition + Quaternion.Euler(0f, 0f, tilt) * orbit;
            electron.sortingOrder = swirl.sortingOrder + (orbit.y < 0f ? 2 : -1);
            electron.enabled = IsVisited;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_player != null || !other.CompareTag("Player") || !other.TryGetComponent(out PlayerController player)) return;

            _player = player;
            _player.Input.OnInteract += HandleInteract;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (_player != null && other.gameObject == _player.gameObject)
                ForgetPlayer();
        }

        private void OnDestroy() => ForgetPlayer();

        private void ForgetPlayer()
        {
            if (_player != null)
                _player.Input.OnInteract -= HandleInteract;
            _player = null;
        }

        private bool CanUse => _player.CurrentState is PlayerState.Idle or PlayerState.Move;

        private void HandleInteract()
        {
            if (CanUse) OnUsed?.Invoke(this, _player);
        }
    }
}
