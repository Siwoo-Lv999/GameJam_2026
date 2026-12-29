using System.Collections;
using Members.PSW._01.Code.MapSystem;
using Members.PSW._01.Code.ScreenSystem;
using UnityEngine;

namespace Members.PSW._01.Code.EndingSystem
{
    /// <summary>엔딩 연출이 끝나면 마지막 장면을 잠깐 보여 준 뒤, 진행을 처음으로 돌리고 타이틀로 간다.</summary>
    [RequireComponent(typeof(EndingZoom))]
    public class EndingExit : MonoBehaviour
    {
        [Tooltip("파일 이름이 게임 씬의 MapSaveManager와 같아야 한다")]
        [SerializeField] private MapSaveManager saveManager;
        [Tooltip("Build Settings에 들어 있어야 한다")]
        [SerializeField] private string titleSceneName = "TitleScene";
        [Tooltip("연구실이 다 보인 뒤 머무는 시간")]
        [SerializeField, Min(0f)] private float delay = 4f;

        private EndingZoom _zoom;

        private void Awake()
        {
            _zoom = GetComponent<EndingZoom>();
            _zoom.OnFinished += HandleFinished;
        }

        private void OnDestroy() => _zoom.OnFinished -= HandleFinished;

        private void HandleFinished() => StartCoroutine(WaitAndLeave());

        private IEnumerator WaitAndLeave()
        {
            yield return new WaitForSeconds(delay);
            // 초기화하지 않으면 타이틀에서 시작할 때마다 엔딩으로 돌아온다
            saveManager.ResetProgress();
            ScreenFader.LoadScene(titleSceneName);
        }
    }
}
