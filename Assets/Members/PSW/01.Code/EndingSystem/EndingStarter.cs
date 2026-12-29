using System.Collections;
using Members.PSW._01.Code.MapSystem;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.ScreenSystem;
using UnityEngine;

namespace Members.PSW._01.Code.EndingSystem
{
    /// <summary>
    /// 최종 보스를 잡으면 사라지는 모습을 보여 준 뒤 엔딩 씬으로 넘어간다.
    /// 엔딩을 끝까지 보지 않고 껐거나 보스와 함께 죽었으면, 게임 씬이 다시 열릴 때 바로 엔딩으로 간다.
    /// </summary>
    public class EndingStarter : MonoBehaviour
    {
        [SerializeField] private MapGenerator map;
        [Tooltip("Build Settings에 들어 있어야 한다")]
        [SerializeField] private string endingSceneName = "EndingScene";
        [Tooltip("보스를 잡은 뒤 화면이 어두워지기 시작할 때까지의 시간. 보스가 사라지는 데 2.6초가 걸린다")]
        [SerializeField, Min(0f)] private float delay = 3.5f;

        private void Start()
        {
            if (map.IsGameCleared) LoadEnding();
            else map.OnGameCleared += HandleGameCleared;
        }

        private void OnDestroy()
        {
            if (map != null) map.OnGameCleared -= HandleGameCleared;
        }

        private void HandleGameCleared() => StartCoroutine(WaitAndLoad());

        private IEnumerator WaitAndLoad()
        {
            if (map.Player.TryGetComponent(out PlayerHealthModule health))
            {
                // 보스와 함께 죽었으면 되살아나는 쪽에 맡긴다. 씬이 다시 열리면 Start에서 엔딩으로 간다
                if (health.IsDead) yield break;
                // 남은 탄이나 독에 죽어 엔딩이 끊기지 않게 한다
                health.StartInvincible(float.MaxValue);
            }

            yield return new WaitForSeconds(delay);
            LoadEnding();
        }

        private void LoadEnding()
        {
            if (!Application.CanStreamedLevelBeLoaded(endingSceneName))
            {
                Debug.LogError($"'{endingSceneName}' 씬이 Build Settings에 없어 엔딩을 볼 수 없습니다.", this);
                return;
            }

            ScreenFader.LoadScene(endingSceneName);
        }
    }
}
