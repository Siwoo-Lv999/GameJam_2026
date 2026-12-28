using System;
using Members.PSW._01.Code.BossSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>플레이어가 들어오면 문을 닫고 보스를 부른다. 보스가 죽으면 문을 연다.</summary>
    public class BossRoom : MonoBehaviour
    {
        // 문이 플레이어 몸 위에서 닫히지 않도록 이만큼 들어온 뒤에 시작한다
        private const float EnterDistance = 4f;

        public event Action OnCleared;

        private GameObject _bossPrefab;
        private GameObject _gate;
        private Rect _inside;
        private HealthModule _bossHealth;
        private PlayerTrigger _trigger;

        public void Setup(GameObject bossPrefab, GameObject gate, Rect inside, bool isLocked)
        {
            _bossPrefab = bossPrefab;
            _gate = gate;
            _inside = inside;
            _gate.SetActive(isLocked);

            Rect area = Rect.MinMaxRect(inside.xMin + EnterDistance, inside.yMin, inside.xMax - EnterDistance, inside.yMax);
            _trigger = PlayerTrigger.Create("EnterTrigger", transform, area);
            _trigger.OnEntered += StartFight;
        }

        public void Unlock() => _gate.SetActive(false);

        private void StartFight(GameObject player)
        {
            _trigger.OnEntered -= StartFight;

            if (_bossPrefab == null)
            {
                Debug.LogWarning("보스 프리팹이 비어 있어 바로 클리어로 처리한다.", this);
                Clear();
                return;
            }

            _gate.SetActive(true);

            // 플레이어 반대편 위쪽에서 나온다
            float x = Mathf.Lerp(_inside.xMin, _inside.xMax, player.transform.position.x < _inside.center.x ? 0.75f : 0.25f);
            Vector3 position = new(x, Mathf.Lerp(_inside.yMin, _inside.yMax, 0.8f));
            GameObject boss = Instantiate(_bossPrefab, position, Quaternion.identity, transform);

            if (boss.TryGetComponent(out WormMoveModule move))
                move.MoveArea = _inside;

            _bossHealth = boss.GetComponent<HealthModule>();
            _bossHealth.OnDead += Clear;
        }

        private void Clear()
        {
            Unlock();
            OnCleared?.Invoke();
        }

        private void OnDestroy()
        {
            if (_bossHealth != null)
                _bossHealth.OnDead -= Clear;
            if (_trigger != null)
                _trigger.OnEntered -= StartFight;
        }
    }
}
