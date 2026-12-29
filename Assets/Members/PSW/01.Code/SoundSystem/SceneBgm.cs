using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using Members.KJS._01.Scripts;
using Members.PSW._01.Code.BossSystem;
using UnityEngine;

namespace Members.PSW._01.Code.SoundSystem
{
    /// <summary>씬이 시작되면 BGM을 반복 재생하고, 보스를 잡으면 다시 튼다. 씬에 SoundManager가 있어야 한다.</summary>
    public class SceneBgm : MonoBehaviour
    {
        [SerializeField] private SoundClipSO bgm;
        [Tooltip("보스를 잡은 뒤 다시 틀 때까지의 시간. 최종 보스 뒤에는 이보다 먼저 엔딩으로 넘어간다")]
        [SerializeField] private float resumeDelay = 5f;

        private void OnEnable() => Boss.OnAnyDefeated += ResumeLater;

        private void OnDisable() => Boss.OnAnyDefeated -= ResumeLater;

        private void Start() => Play();

        private void ResumeLater(Vector2 position)
        {
            CancelInvoke(nameof(Play));
            Invoke(nameof(Play), resumeDelay);
        }

        // 그사이 다른 보스전이 시작됐으면 그 브금을 그대로 둔다
        private void Play()
        {
            if (!ServiceLocator.TryGet(out SoundManager sound) || sound.CurrentBgm != null) return;
            if (sound.TryGetComponent<GameplayMusic>(out var music) && music.TryPlayExploration()) return;
            sound.Play(bgm);
        }
    }
}
