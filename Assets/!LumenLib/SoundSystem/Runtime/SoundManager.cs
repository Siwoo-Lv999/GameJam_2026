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

        private SoundPlayer _currentBgm;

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

        public void StopBGM()
        {
            if (_currentBgm == null)
                return;

            _currentBgm.ReturnToPool();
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
