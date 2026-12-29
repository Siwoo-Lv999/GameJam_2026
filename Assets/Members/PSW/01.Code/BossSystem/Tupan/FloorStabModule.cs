using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using Members.PSW._01.Code.BossSystem.Hydra;
using Members.PSW._01.Code.BossSystem.Tardigrade;
using UnityEngine;

namespace Members.PSW._01.Code.BossSystem.Tupan
{
    /// <summary>보스의 꼬리와 똑같이 생긴 촉수가 바닥에서 솟아 위로 찌른다.</summary>
    public class FloorStabModule : MonoModule
    {
        private class Spike
        {
            public HydraTentacle tentacle;
            public float endTime;
            public bool isActive;
        }

        [Tooltip("바닥에서 솟는 높이")]
        [SerializeField] private float height = 9f;
        [Tooltip("플레이어가 높은 발판에 있으면 이만큼 더 위까지 찌른다")]
        [SerializeField] private float headroom = 2f;
        [Tooltip("다 찌른 뒤 가늘어지며 사라지는 시간")]
        [SerializeField] private float hideTime = 0.25f;
        [Tooltip("화면을 가린 아메바보다 앞에 그려야 예고를 보고 피할 수 있다")]
        [SerializeField] private int sortingOrder = 60;
        [SerializeField] private LayerMask whatIsGround;

        // 뿌리가 바닥 위로 떠 보이지 않게 살짝 묻는다
        private const float RootDepth = 0.1f;

        private readonly List<Spike> _spikes = new();

        private TupanBodyModule _body;
        private HydraTentacle _template;

        /// <summary>아직 바닥에 남은 촉수가 있는지</summary>
        public bool IsBusy => _spikes.Exists(spike => spike.isActive);

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _body = owner.GetModule<TupanBodyModule>();

            // 꼬리는 싸우면서 굵기와 색이 바뀌므로 처음 모습을 따로 떠 둔다
            _template = Instantiate(_body.Tail, transform.position, Quaternion.identity, owner.transform.parent);
            _template.name = "FloorTentacle";
            _template.gameObject.SetActive(false);
            foreach (LineRenderer line in _template.GetComponentsInChildren<LineRenderer>(true))
                line.sortingOrder = sortingOrder;
        }

        private void OnDestroy()
        {
            if (_template != null) Destroy(_template.gameObject);
            foreach (Spike spike in _spikes)
                if (spike.tentacle != null) Destroy(spike.tentacle.gameObject);
        }

        /// <summary>target 바로 밑과 그 양옆에서 count개가 솟는다.</summary>
        public void Stab(TentacleStab stab, Vector2 target, int count, float spacing)
        {
            Rect area = _body.MoveArea;
            for (int i = 0; i < count; i++)
            {
                float x = target.x + (i - (count - 1) * 0.5f) * spacing;
                if (RoomFloor.HasArea(area) && (x < area.xMin || x > area.xMax)) continue;

                float floor = RoomFloor.GetHeight(area, new Vector2(x, target.y), whatIsGround);
                Launch(stab, new Vector2(x, floor - RootDepth), Mathf.Max(floor + height, target.y + headroom));
            }
        }

        public void CancelAll()
        {
            foreach (Spike spike in _spikes)
            {
                if (!spike.isActive) continue;

                spike.tentacle.Cancel();
                spike.endTime = Mathf.Min(spike.endTime, Time.time);
            }
        }

        private void Launch(TentacleStab stab, Vector2 root, float top)
        {
            Spike spike = GetFree();
            HydraTentacle tentacle = spike.tentacle;

            tentacle.transform.position = root;
            tentacle.gameObject.SetActive(true);
            tentacle.ResetPose();
            tentacle.SetWidthScale(1f);
            tentacle.Stab(stab, new Vector2(root.x, top));

            spike.isActive = true;
            spike.endTime = Time.time + stab.aimTime + stab.lockTime + stab.holdTime
                            + (top - root.y) / Mathf.Max(stab.strikeSpeed, 1f);
        }

        private Spike GetFree()
        {
            Spike spike = _spikes.Find(s => !s.isActive);
            if (spike != null) return spike;

            spike = new Spike { tentacle = Instantiate(_template, _template.transform.parent) };
            _spikes.Add(spike);
            return spike;
        }

        private void Update()
        {
            foreach (Spike spike in _spikes)
            {
                if (!spike.isActive || Time.time < spike.endTime) continue;

                float progress = (Time.time - spike.endTime) / Mathf.Max(hideTime, 0.01f);
                spike.tentacle.SetWidthScale(1f - Mathf.Clamp01(progress));
                if (progress < 1f) continue;

                // 꺼져 있는 동안 하던 동작이 남지 않게 한다
                spike.tentacle.Cancel();
                spike.tentacle.gameObject.SetActive(false);
                spike.isActive = false;
            }
        }
    }
}
