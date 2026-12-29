using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 보스방 입구를 막는 덩굴. 목표를 하나 해낼 때마다 불빛이 하나 켜지고 덩굴이 한 겹 시들어 떨어진다.
    /// 멀리서 해낸 것도 플레이어가 볼 수 있게, 문이 화면에 들어온 뒤에 바뀐다.
    /// </summary>
    public class BossSeal : MonoBehaviour
    {
        /// <summary>목표 하나에 걸린 불빛과 덩굴</summary>
        [Serializable]
        private struct Stage
        {
            [Tooltip("목표를 해내면 켜지는 빛")]
            public GameObject light;
            public LineRenderer[] vines;
        }

        [SerializeField] private Stage[] stages;
        [SerializeField] private Collider2D blocker;
        [Tooltip("화면에 보이는지 확인할 그림")]
        [SerializeField] private Renderer visibleCheck;
        [Tooltip("문이 보인 뒤와 불빛 사이에 쉬는 시간")]
        [SerializeField] private float delay = 0.4f;
        [SerializeField] private float fallTime = 0.8f;
        [SerializeField] private float fallDistance = 2.5f;

        // 맵을 만들 때 채워져 씬에 저장된다
        [SerializeField, HideInInspector] private int zone;
        [SerializeField, HideInInspector] private BossRoom room;
        [SerializeField, HideInInspector] private SealTarget[] targets;

        /// <summary>목표를 하나 해냈을 때</summary>
        public event Action OnProgress;

        /// <summary>필요한 목표 수</summary>
        public int TargetCount => stages.Length;
        public int Zone => zone;
        public IReadOnlyList<SealTarget> Targets => targets;
        public bool IsOpen => !blocker.enabled;

        // 문에 보여 준 목표 수
        private int _shown;
        private bool _isShowing;

        public void Setup(int zoneIndex, BossRoom bossRoom, SealTarget[] sealTargets)
        {
            zone = zoneIndex;
            room = bossRoom;
            targets = sealTargets;
        }

        /// <summary>저장된 진행을 되살린다. 이미 잡은 보스의 문은 열려 있다.</summary>
        public void Restore(ICollection<int> broken)
        {
            for (int i = 0; i < targets.Length; i++)
            {
                if (room.IsCleared || broken.Contains(i)) targets[i].RestoreBroken();
                else targets[i].OnBroken += HandleBroken;
            }

            while (_shown < CountDone())
                ShowStage(_shown++, 1f);
            blocker.enabled = _shown < stages.Length;
        }

        private void HandleBroken() => OnProgress?.Invoke();

        // 자리가 모자라 목표가 적게 놓였으면 그만큼은 해낸 것으로 쳐서 문이 영영 잠기지 않게 한다
        private int CountDone()
        {
            int left = 0;
            foreach (SealTarget target in targets)
                if (!target.IsBroken) left++;
            return stages.Length - left;
        }

        private void Update()
        {
            if (!_isShowing && visibleCheck.isVisible && _shown < CountDone())
                StartCoroutine(ShowNext());
        }

        private IEnumerator ShowNext()
        {
            _isShowing = true;
            yield return new WaitForSeconds(delay);

            for (float time = 0f; time < fallTime; time += Time.deltaTime)
            {
                ShowStage(_shown, time / fallTime);
                yield return null;
            }

            ShowStage(_shown++, 1f);
            blocker.enabled = _shown < stages.Length;
            _isShowing = false;
        }

        private void ShowStage(int index, float progress)
        {
            stages[index].light.SetActive(true);
            foreach (LineRenderer vine in stages[index].vines)
            {
                Color color = vine.startColor;
                color.a = 1f - progress;
                vine.startColor = vine.endColor = color;
                vine.transform.localPosition = Vector3.down * (fallDistance * progress * progress);
                vine.enabled = progress < 1f;
            }
        }
    }
}
