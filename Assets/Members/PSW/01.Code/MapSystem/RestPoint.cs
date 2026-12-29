using System;
using System.Collections;
using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using Members.PSW._01.Code.CombatSystem;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.Modules;
using Members.PSW._01.Code.PlayerSystem.States;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>가까이에서 상호작용 키를 누르면 유리병에 들어가 쉰다. 체력과 갈고리 게이지를 모두 채우고 알린다. 다시 누르면 나온다.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class RestPoint : MonoBehaviour
    {
        [SerializeField] private GameObject emptyBottle;
        [Tooltip("병 안에서 자는 애니메이션. 쉬는 동안 빈 병 대신 켠다")]
        [SerializeField] private GameObject sleepingBottle;
        [Tooltip("쉴 수 있을 때 띄우는 키 안내")]
        [SerializeField] private GameObject prompt;
        [Tooltip("죽었다가 병 안에서 되살아난 뒤 스스로 나올 때까지의 시간")]
        [SerializeField] private float respawnSleepTime = 2f;
        [Tooltip("병에 들어가 쉬기 시작할 때 나고, 나오면 멈춘다")]
        [SerializeField] private SoundClipSO restSound;

        public event Action OnRested;

        // 가까이 있거나 안에서 쉬는 플레이어
        private PlayerController _player;
        private bool _isResting;
        private PlayerController _respawnPlayer;

        private bool CanRest => !_isResting && _player.CurrentState is (PlayerState.Idle or PlayerState.Move);

        private void Awake()
        {
            ShowSleeping(false);
            prompt.SetActive(false);
        }

        private void Update() => prompt.SetActive(_player != null && CanRest);

        /// <summary>씬이 시작될 때 player가 이 병 안에서 자다가 깨어나게 한다. Start 전에 불러야 한다.</summary>
        public void SetRespawn(PlayerController player) => _respawnPlayer = player;

        private IEnumerator Start()
        {
            if (_respawnPlayer == null) yield break;

            SetPlayer(_respawnPlayer);
            // 맵이 방금 옮긴 위치를 콜라이더에도 반영해야 발 높이를 제대로 잰다
            Physics2D.SyncTransforms();
            Rest();
            yield return new WaitForSeconds(respawnSleepTime);
            WakeUp();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_player != null || !other.CompareTag("Player") || !other.TryGetComponent(out PlayerController player)) return;

            SetPlayer(player);
        }

        private void SetPlayer(PlayerController player)
        {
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
            // 되살아난 뒤 키로 먼저 나왔으면 저절로 깨우지 않는다
            StopAllCoroutines();

            if (_isResting) WakeUp();
            else if (CanRest) Rest();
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
            if (ServiceLocator.TryGet(out SoundManager sound)) sound.Play(restSound);

            health.Heal(health.MaxHealth);
            _player.GetModule<GrappleHookModule>().FillCharge();
            OnRested?.Invoke();
        }

        private void WakeUp()
        {
            _isResting = false;
            ShowSleeping(false);
            if (ServiceLocator.TryGet(out SoundManager sound)) sound.Stop(restSound);
            _player.ChangeState(PlayerState.Idle);
        }

        private void ShowSleeping(bool isSleeping)
        {
            emptyBottle.SetActive(!isSleeping);
            sleepingBottle.SetActive(isSleeping);
        }
    }
}
