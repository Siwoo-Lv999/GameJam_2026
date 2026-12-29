using System.Collections;
using System.Linq;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>상호작용 키로 잠그는 밸브. 잠그면 같은 방의 물이 빠진다.</summary>
    [RequireComponent(typeof(InteractArea))]
    public class WaterValve : SealTarget
    {
        [SerializeField] private Transform wheel;
        [Tooltip("잠그기 전에만 켜는 빛")]
        [SerializeField] private GameObject glow;
        [SerializeField] private float turnTime = 1.1f;
        [SerializeField] private float turnAngle = 540f;

        // 맵을 만들 때 채워져 씬에 저장된다
        [SerializeField, HideInInspector] private MapWater[] waters = System.Array.Empty<MapWater>();

        public override bool PrefersPool => true;

        public override void Connect(Transform map, Rect room)
        {
            // 웅덩이는 방 바닥보다 아래에 있다
            room.yMin -= 1f;
            waters = map.GetComponentsInChildren<MapWater>(true).Where(water => water.Area.Overlaps(room)).ToArray();
        }

        private void Awake() => GetComponent<InteractArea>().OnInteracted += _ => Break();

        protected override void ShowBroken(bool isInstant)
        {
            GetComponent<InteractArea>().enabled = false;
            if (isInstant)
            {
                Close(true);
                return;
            }

            StartCoroutine(Turn());
        }

        private IEnumerator Turn()
        {
            for (float time = 0f; time < turnTime; time += Time.deltaTime)
            {
                wheel.localRotation = Quaternion.Euler(0f, 0f, -turnAngle * Mathf.SmoothStep(0f, 1f, time / turnTime));
                yield return null;
            }

            Close(false);
        }

        private void Close(bool isInstant)
        {
            wheel.localRotation = Quaternion.Euler(0f, 0f, -turnAngle);
            glow.SetActive(false);
            foreach (MapWater water in waters)
                if (water != null) water.Drain(isInstant);
        }
    }
}
