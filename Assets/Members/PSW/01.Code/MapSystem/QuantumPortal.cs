using System;
using _LumenLib.PoolingSystem.Runtime;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.States;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 포탈 방과 지상에 있는 양자 포탈. 포탈 방의 것은 플레이어가 방에 처음 들어오면 이어지고 지상의 것은 처음부터 들른 것으로 친다.
    /// 플레이어가 다가오면 풀에서 꺼낸 파티클로 열리고 멀어지면 닫힌다. 앞에서 상호작용 키를 누르면 알린다.
    /// 어디로 갈지 고르고 옮기는 일은 PortalScreen이 한다.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class QuantumPortal : MonoBehaviour
    {
        [Tooltip("가까이 가면 여는 파티클. PoolManager에서 꺼낸다")]
        [SerializeField] private PortalEffect effectPrefab;
        [Tooltip("파티클이 열리는 자리의 높이")]
        [SerializeField] private float effectHeight = 2.1f;
        [Tooltip("앞에 서면 띄우는 키 안내")]
        [SerializeField] private GameObject prompt;
        [Tooltip("플레이어가 이 거리 안에 들어오면 열린다")]
        [SerializeField] private float openDistance = 9f;
        [Tooltip("이만큼 멀어지면 닫힌다. 경계에서 깜빡이지 않게 openDistance보다 크게 둔다")]
        [SerializeField] private float closeDistance = 11f;

        // 맵을 만들 때 정해져 씬에 저장된다
        [SerializeField, HideInInspector] private Color color = Color.white;
        [SerializeField, HideInInspector] private PlayerTrigger roomTrigger;

        public event Action OnVisited;
        /// <summary>포탈 앞에서 상호작용 키를 눌렀을 때</summary>
        public event Action<QuantumPortal, PlayerController> OnUsed;

        public bool IsVisited { get; private set; }
        public Color Color => color;

        private PlayerController _player;
        private Transform _target;
        private PortalEffect _effect;

        /// <summary>처음부터 들른 것으로 치는 포탈로 만든다.</summary>
        public void Setup(Color portalColor) => color = portalColor;

        /// <summary>room은 들어오면 들른 것으로 치는 방의 범위</summary>
        public void Setup(Color portalColor, Rect room)
        {
            Setup(portalColor);
            roomTrigger = PlayerTrigger.Create("Portal Room", transform, room);
        }

        private void Awake() => prompt.SetActive(false);

        // 플레이 중에 맵을 만들면 Awake가 Setup보다 먼저 불린다
        private void Start()
        {
            _target = GameObject.FindGameObjectWithTag("Player").transform;
            if (roomTrigger != null) roomTrigger.OnEntered += Visit;
            else RestoreVisited();
        }

        /// <summary>저장에서 불러온, 전에 들른 포탈로 만든다. 알리지 않는다.</summary>
        public void RestoreVisited() => IsVisited = true;

        private void Visit(GameObject _)
        {
            if (IsVisited) return;
            IsVisited = true;
            OnVisited?.Invoke();
        }

        private void Update()
        {
            prompt.SetActive(_player != null && CanUse);

            float distance = Vector2.Distance(_target.position, transform.position);
            if (_effect == null && distance < openDistance) Open();
            else if (_effect != null && distance > closeDistance) Close();
        }

        private void Open()
        {
            Vector3 position = transform.position + Vector3.up * effectHeight;
            _effect = PoolManager.Spawn(effectPrefab, position, Quaternion.identity);
            _effect.Open(color);
        }

        // 다 닫히면 스스로 풀로 돌아간다
        private void Close()
        {
            _effect.Close();
            _effect = null;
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
