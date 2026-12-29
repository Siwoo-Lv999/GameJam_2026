using System;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.States;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>플레이어가 안에 서 있으면 키 안내를 띄우고, 상호작용 키를 누르면 알린다. 끄면 쓸 수 없다.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class InteractArea : MonoBehaviour
    {
        [Tooltip("가까이 가면 띄우는 키 안내")]
        [SerializeField] private GameObject prompt;

        public event Action<PlayerController> OnInteracted;

        private PlayerController _player;

        private bool CanUse => enabled && _player != null && _player.CurrentState is PlayerState.Idle or PlayerState.Move;

        private void Awake() => prompt.SetActive(false);

        private void Update() => prompt.SetActive(CanUse);

        private void OnDisable() => prompt.SetActive(false);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_player != null || !other.CompareTag("Player") || !other.TryGetComponent(out PlayerController player)) return;

            _player = player;
            _player.Input.OnInteract += HandleInteract;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (_player != null && other.gameObject == _player.gameObject) ForgetPlayer();
        }

        private void OnDestroy() => ForgetPlayer();

        private void ForgetPlayer()
        {
            if (_player != null) _player.Input.OnInteract -= HandleInteract;
            _player = null;
        }

        private void HandleInteract()
        {
            if (CanUse) OnInteracted?.Invoke(_player);
        }
    }
}
