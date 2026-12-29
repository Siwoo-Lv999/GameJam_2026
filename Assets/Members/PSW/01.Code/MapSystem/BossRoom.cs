using System;
using System.Collections;
using Members.PSW._01.Code.BossSystem;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>플레이어가 들어오면 문을 닫고, 방 가운데까지 오면 보스를 부른다. 이미 본 보스는 바로 부른다. 보스가 죽으면 문을 연다. 최종 보스방은 재단에서 불러야 보스가 나온다.</summary>
    public class BossRoom : MonoBehaviour
    {
        // 문이 플레이어 몸 위에서 닫히지 않도록 이만큼 들어온 뒤에 시작한다
        private const float EnterDistance = 4f;
        // 방 가운데에서 이만큼 앞까지 오면 가운데에 온 것으로 친다
        private const float CenterDistance = 1.5f;

        public event Action<GameObject, Boss> OnSummoned;
        public event Action OnCleared;
        /// <summary>보스 등장 연출이 시작될 때 이 방을 알린다</summary>
        public event Action<BossRoom> OnIntroPlayed;

        public bool IsCleared { get; private set; }
        public Rect Inside => inside;
        /// <summary>여기서 나오는 보스의 체력에 곱하는 값</summary>
        public float HealthScale { get; set; } = 1f;
        /// <summary>보스가 나올 때 보여 줄 연출. 없으면 들어오자마자 바로 싸운다</summary>
        public BossIntro IntroPrefab { get; set; }
        /// <summary>여기서 나오는 보스의 프리팹 이름</summary>
        public string BossName => bossPrefab != null ? bossPrefab.name : string.Empty;
        /// <summary>문 바깥쪽 바로 앞</summary>
        public Vector2 Entrance
        {
            get
            {
                Vector2 door = gate.transform.position;
                return door + Vector2.right * (Mathf.Sign(door.x - inside.center.x) * EnterDistance);
            }
        }

        // 맵을 만들 때 채워져 씬에 저장된다
        [SerializeField] private GameObject bossPrefab;
        [SerializeField] private GameObject gate;
        [SerializeField] private Rect inside;
        [SerializeField] private PlayerTrigger trigger;

        private BossGroup _bossGroup;

        public void Setup(GameObject boss, GameObject door, Rect area)
        {
            bossPrefab = boss;
            gate = door;
            inside = area;
            gate.SetActive(false);

            Rect enterArea = Rect.MinMaxRect(inside.xMin + EnterDistance, inside.yMin, inside.xMax - EnterDistance, inside.yMax);
            trigger = PlayerTrigger.Create("EnterTrigger", transform, enterArea);
        }

        // 플레이 중에 만들면 Awake가 Setup보다 먼저 불린다
        private void Start() => trigger.OnEntered += StartFight;

        /// <summary>들어와도 싸움이 시작되지 않고, Summon을 부를 때까지 문을 열어 둔다.</summary>
        public void WaitForSummon()
        {
            trigger.gameObject.SetActive(false);
            Unlock();
        }

        public void Lock() => gate.SetActive(true);

        public void Unlock() => gate.SetActive(false);

        /// <summary>저장에서 불러왔을 때 이미 잡은 방으로 만든다. 보스가 다시 나오지 않는다.</summary>
        public void RestoreCleared()
        {
            IsCleared = true;
            trigger.gameObject.SetActive(false);
            Unlock();
        }

        private void StartFight(GameObject player)
        {
            trigger.OnEntered -= StartFight;
            Lock();
            StartCoroutine(WaitForCenter(player.transform));
        }

        private IEnumerator WaitForCenter(Transform player)
        {
            bool isFromLeft = player.position.x < inside.center.x;
            float side = isFromLeft ? 1f : -1f;
            // 가운데까지 기다리는 것도 연출이라, 연출이 없으면 기다리지 않는다
            while (IntroPrefab != null && (inside.center.x - player.position.x) * side > CenterDistance)
                yield return null;

            // 들어온 쪽의 반대편 위쪽에서 나온다
            float x = Mathf.Lerp(inside.xMin, inside.xMax, isFromLeft ? 0.75f : 0.25f);
            Vector3 position = new(x, Mathf.Lerp(inside.yMin, inside.yMax, 0.8f));
            Summon(position);
        }

        /// <summary>문을 닫고 position에 보스를 부른다.</summary>
        public void Summon(Vector2 position)
        {
            if (bossPrefab == null)
            {
                Debug.LogWarning("보스 프리팹이 비어 있어 바로 클리어로 처리한다.", this);
                Clear();
                return;
            }

            Lock();

            GameObject instance = Instantiate(bossPrefab, position, Quaternion.identity, transform);

            if (instance.TryGetComponent(out IBossArea area))
                area.MoveArea = inside;

            // 보스가 분열하면 전부 죽어야 끝난다
            Boss boss = instance.GetComponent<Boss>();
            boss.ScaleHealth(HealthScale);
            _bossGroup = boss.Group;
            _bossGroup.OnDefeated += Clear;
            OnSummoned?.Invoke(bossPrefab, boss);

            if (IntroPrefab == null) return;
            Instantiate(IntroPrefab, transform).Play(boss);
            OnIntroPlayed?.Invoke(this);
        }

        private void Clear()
        {
            IsCleared = true;
            Unlock();
            OnCleared?.Invoke();
        }

        private void OnDestroy()
        {
            if (_bossGroup != null)
                _bossGroup.OnDefeated -= Clear;
            if (trigger != null)
                trigger.OnEntered -= StartFight;
        }
    }
}
