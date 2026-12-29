using System;
using System.Collections;
using System.Collections.Generic;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.States;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 최종 보스방 가운데의 재단. 보스를 잡을 때마다 구슬이 하나씩 저절로 올라오고,
    /// 모두 모인 뒤 가까이에서 상호작용 키를 누르면 구슬이 한곳에 모여 최종 보스를 부른다.
    /// 멀리서 잡은 보스의 구슬도 플레이어가 볼 수 있게, 재단이 화면에 들어온 뒤에 올라온다.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class OrbAltar : MonoBehaviour
    {
        [Tooltip("받침 하나. 보스 수만큼 복제해서 나란히 놓는다")]
        [SerializeField] private AltarSlot slotTemplate;
        [SerializeField] private float slotSpacing = 1.35f;
        [Tooltip("구슬이 모두 모이면 빛나는 문양")]
        [SerializeField] private SpriteRenderer sign;
        [SerializeField] private Color signColor = new(0.8f, 0.55f, 1f);
        [Tooltip("소환할 수 있을 때 띄우는 키 안내")]
        [SerializeField] private GameObject prompt;

        [Header("Orb")]
        [Tooltip("재단이 보인 뒤와 구슬 사이에 쉬는 시간")]
        [SerializeField] private float delay = 0.5f;
        [SerializeField] private float riseTime = 0.9f;

        [Header("Summon")]
        [Tooltip("재단 밑에서 이만큼 위에 구슬이 모이고, 거기서 보스가 나온다")]
        [SerializeField] private float gatherHeight = 5.5f;
        [SerializeField] private float gatherTime = 1.8f;
        [Tooltip("구슬이 모인 자리에서 번쩍이는 빛")]
        [SerializeField] private Light2D flash;
        [SerializeField] private float flashIntensity = 4f;
        [SerializeField] private float flashFadeTime = 0.8f;

        private static readonly Color DimSign = new(0.3f, 0.26f, 0.38f);

        /// <summary>소환을 시작했을 때. 이때 문을 닫는다</summary>
        public event Action OnActivated;
        /// <summary>보스가 나올 때. 나올 자리를 넘긴다</summary>
        public event Action<Vector2> OnSummoned;

        /// <summary>구슬이 모두 올라와서 소환할 수 있는지</summary>
        public bool IsReady => !_isUsed && !_isRising && _slots.Count > 0 && _slots.TrueForAll(slot => slot.HasOrb);

        private readonly List<AltarSlot> _slots = new();
        // 잡았지만 아직 구슬을 보여 주지 않은 보스
        private readonly Queue<int> _waiting = new();
        private readonly HashSet<int> _placed = new();
        private PlayerController _player;
        private bool _isRising;
        private bool _isUsed;

        /// <summary>보스마다 하나씩 받침을 놓는다. 색은 구슬 색이다.</summary>
        public void Setup(IReadOnlyList<Color> colors)
        {
            for (int i = 0; i < colors.Count; i++)
            {
                AltarSlot slot = Instantiate(slotTemplate, slotTemplate.transform.parent);
                slot.transform.localPosition = slotTemplate.transform.localPosition
                    + Vector3.right * ((i - (colors.Count - 1) * 0.5f) * slotSpacing);
                slot.gameObject.SetActive(true);
                slot.Setup(colors[i]);
                _slots.Add(slot);
            }

            slotTemplate.gameObject.SetActive(false);
            prompt.SetActive(false);
            flash.enabled = false;
            sign.color = DimSign;
        }

        /// <summary>저장에서 불러온 구슬을 바로 올려 둔다.</summary>
        public void RestoreOrb(int index)
        {
            if (_placed.Add(index)) _slots[index].Rise(1f);
        }

        /// <summary>최종 보스를 이미 잡았으면 더는 쓰지 않는다.</summary>
        public void RestoreUsed() => _isUsed = true;

        /// <summary>구슬을 하나 올린다. 이미 올린 구슬이면 아무 일도 없다.</summary>
        public void AddOrb(int index)
        {
            if (_placed.Add(index)) _waiting.Enqueue(index);
        }

        private void Update()
        {
            if (!_isRising && _waiting.Count > 0 && sign.isVisible)
                StartCoroutine(ShowNext());

            bool isReady = IsReady;
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
            if (!_isUsed) sign.color = isReady ? Color.Lerp(DimSign, signColor, pulse) : DimSign;
            prompt.SetActive(isReady && _player != null);
        }

        private IEnumerator ShowNext()
        {
            _isRising = true;
            yield return new WaitForSeconds(delay);

            AltarSlot slot = _slots[_waiting.Dequeue()];
            for (float time = 0f; time < riseTime; time += Time.deltaTime)
            {
                slot.Rise(time / riseTime);
                yield return null;
            }

            slot.Rise(1f);
            _isRising = false;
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

        private void HandleInteract()
        {
            if (IsReady && _player.CurrentState is (PlayerState.Idle or PlayerState.Move))
                StartCoroutine(Summon());
        }

        private IEnumerator Summon()
        {
            _isUsed = true;
            sign.color = signColor;
            OnActivated?.Invoke();

            Vector2 point = (Vector2)transform.position + Vector2.up * gatherHeight;
            flash.transform.position = new Vector3(point.x, point.y, flash.transform.position.z);
            flash.enabled = true;

            for (float time = 0f; time < gatherTime; time += Time.deltaTime)
            {
                float progress = time / gatherTime;
                foreach (AltarSlot slot in _slots)
                    slot.Gather(point, progress);
                flash.intensity = flashIntensity * progress * progress;
                yield return null;
            }

            foreach (AltarSlot slot in _slots)
                slot.Hide();
            OnSummoned?.Invoke(point);

            for (float time = 0f; time < flashFadeTime; time += Time.deltaTime)
            {
                float left = 1f - time / flashFadeTime;
                flash.intensity = flashIntensity * left;
                sign.color = Color.Lerp(DimSign, signColor, left);
                yield return null;
            }

            flash.enabled = false;
            sign.color = DimSign;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * gatherHeight, 0.5f);
        }
    }
}
