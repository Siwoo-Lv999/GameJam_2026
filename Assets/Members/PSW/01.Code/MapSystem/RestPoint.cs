using System;
using Members.PSW._01.Code.CombatSystem;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.States;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>가까이에서 상호작용 키를 누르면 유리병에 들어가 쉰다. 체력을 모두 채우고 알린다. 다시 누르면 나온다.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class RestPoint : MonoBehaviour
    {
        [SerializeField] private GameObject emptyBottle;
        [Tooltip("병 안에서 자는 애니메이션. 쉬는 동안 빈 병 대신 켠다")]
        [SerializeField] private GameObject sleepingBottle;

        public event Action OnRested;

        // 가까이 있거나 안에서 쉬는 플레이어
        private PlayerController _player;
        private bool _isResting;

        private void Awake() => ShowSleeping(false);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_player != null || !other.CompareTag("Player") || !other.TryGetComponent(out PlayerController player)) return;

            _player = player;
            _player.Input.OnInteract += HandleInteract;
        }

        // 쉬는 동안에는 플레이어가 물리에서 빠져서 나간 것처럼 불린다
        private void OnTriggerExit2D(Collider2D other)
        {
            if (!_isResting && _player != null && other.gameObject == _player.gameObject)
                ForgetPlayer();
        }

        private void OnDestroy() => ForgetPlayer();

        private void ForgetPlayer()
        {
            if (_player != null)
                _player.Input.OnInteract -= HandleInteract;
            _player = null;
        }

        private void HandleInteract()
        {
            if (_isResting) WakeUp();
            else if (_player.CurrentState is PlayerState.Idle or PlayerState.Move) Rest();
        }

        private void Rest()
        {
            if (!_player.TryGetComponent(out HealthModule health) || health.IsDead) return;

            _isResting = true;
            // 나올 때 병 앞 바닥에 서 있도록 옮긴다. 비탈에서 눌러도 땅에 파묻히지 않는다
            Vector3 position = _player.transform.position;
            float footOffset = position.y - _player.GetComponent<Collider2D>().bounds.min.y;
            _player.transform.position = new Vector3(transform.position.x, transform.position.y + footOffset, position.z);
            _player.ChangeState(PlayerState.Rest);
            ShowSleeping(true);

            health.Heal(health.MaxHealth);
            OnRested?.Invoke();
        }

        private void WakeUp()
        {
            _isResting = false;
            ShowSleeping(false);
            _player.ChangeState(PlayerState.Idle);
        }

        private void ShowSleeping(bool isSleeping)
        {
            emptyBottle.SetActive(!isSleeping);
            sleepingBottle.SetActive(isSleeping);
        }
    }
}
