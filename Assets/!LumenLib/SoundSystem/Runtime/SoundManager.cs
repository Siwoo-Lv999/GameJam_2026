using _LumenLib.PoolingSystem.Runtime;
using _LumenLib.ServiceLocatorSystem;
using UnityEngine;
using UnityEngine.Audio;

namespace _LumenLib.SoundSystem.Runtime
{
    public class SoundManager : MonoBehaviour
    {
        [SerializeField] private PoolingObjectDataSO soundPlayerData;
        [SerializeField] private AudioMixerGroup bgmGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup uiGroup;

        /// <summary>지금 흐르는 BGM. 없거나 줄어드는 중이면 null</summary>
        public SoundClipSO CurrentBgm => _currentBgm != null ? _currentBgm.Data : null;

        private SoundPlayer _currentBgm;

        public float BgmTime
        {
            get => _currentBgm ? _currentBgm.PlaybackTime : 0f;
            set { if (_currentBgm) _currentBgm.PlaybackTime = value; }
        }

        private void Awake() => ServiceLocator.Register(this);

        private void OnDestroy() => ServiceLocator.Unregister(this);

        public void Play(SoundClipSO data)
        {
            if (data == null || data.Clip == null)
                return;

            if (data.Type == SoundType.BGM)
                StopBGM();

            SoundPlayer player = (SoundPlayer)ServiceLocator.Get<PoolManager>().Pop(soundPlayerData.ID, transform.position);
            player.Play(data, GetGroup(data.Type));

            if (data.Type == SoundType.BGM)
                _currentBgm = player;
        }

        /// <summary>data로 재생 중인 소리만 모두 멈춘다. fadeTime을 주면 그동안 줄이며 멈춘다.</summary>
        public void Stop(SoundClipSO data, float fadeTime = 0f)
        {
            if (data == null)
                return;

            if (_currentBgm != null && _currentBgm.Data == data)
                _currentBgm = null;

            SoundPlayer.Stop(data, fadeTime);
        }

        public void StopBGM()
        {
            if (_currentBgm == null)
                return;

            _currentBgm.ReturnToPool();
            _currentBgm = null;
        }

        /// <summary>duration초에 걸쳐 BGM을 줄인 뒤 멈춘다.</summary>
        public void FadeOutBGM(float duration)
        {
            if (_currentBgm == null)
                return;

            _currentBgm.FadeOut(duration);
            _currentBgm = null;
        }

        public void StopAll()
        {
            SoundPlayer.StopAll();
            _currentBgm = null;
        }

        private AudioMixerGroup GetGroup(SoundType type) => type switch
        {
            SoundType.BGM => bgmGroup,
            SoundType.UI => uiGroup,
            _ => sfxGroup
        };
    }
}
