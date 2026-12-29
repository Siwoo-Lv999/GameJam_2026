using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.CombatSystem;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tardigrade
{
    /// <summary>전투가 시작되면 방 바닥에 기포를 뿜는 이끼를 심고, 물곰이 죽으면 시들게 한다.</summary>
    public class MossModule : MonoModule
    {
        [SerializeField] private MossVent ventPrefab;
        [Tooltip("방 너비에서 심을 자리 (0이 왼쪽 벽, 1이 오른쪽 벽)")]
        [SerializeField] private float[] places = { 0.25f, 0.5f, 0.75f };
        [Tooltip("옆 이끼보다 이만큼 늦게 뿜는다")]
        [SerializeField] private float delay = 2.2f;
        [Tooltip("방 크기를 모를 때 물곰 양옆으로 심는 범위")]
        [SerializeField] private float searchWidth = 24f;

        private readonly List<MossVent> _vents = new();
        private TardigradeBodyModule _body;
        private HealthModule _health;
        private bool _isPlanted;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _body = owner.GetModule<TardigradeBodyModule>();
            _health = owner.GetComponent<HealthModule>();
            _health.OnDead += WitherAll;
        }

        private void OnDestroy()
        {
            if (_health != null)
                _health.OnDead -= WitherAll;
        }

        // 보스방이 방 크기를 넣어 준 뒤에 심는다
        private void Update()
        {
            if (_isPlanted || !_body.IsGrounded) return;
            _isPlanted = true;

            Rect area = _body.MoveArea;
            bool hasArea = RoomFloor.HasArea(area);

            for (int i = 0; i < places.Length; i++)
            {
                float x = hasArea
                    ? Mathf.Lerp(area.xMin, area.xMax, places[i])
                    : _body.Position.x + (places[i] - 0.5f) * searchWidth;

                MossVent vent = Instantiate(ventPrefab, new Vector3(x, _body.GetFloor(x)), Quaternion.identity, transform.parent);
                vent.Delay(delay * i);
                _vents.Add(vent);
            }
        }

        private void WitherAll()
        {
            foreach (MossVent vent in _vents)
                if (vent != null) vent.Wither();
            _vents.Clear();
        }
    }
}
