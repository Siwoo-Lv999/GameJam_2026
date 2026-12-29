using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using UnityEngine;

namespace Members.PSW._01.Code.SoundSystem
{
    /// <summary>씬이 시작되면 BGM을 반복 재생한다. 씬에 SoundManager가 있어야 한다.</summary>
    public class SceneBgm : MonoBehaviour
    {
        [SerializeField] private SoundClipSO bgm;

        private void Start()
        {
            if (ServiceLocator.TryGet(out SoundManager sound)) sound.Play(bgm);
        }
    }
}
