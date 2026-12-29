using _LumenLib.SoundSystem.Runtime;
using Members.PSW._01.Code.MapSystem;
using UnityEngine;
using UnityEngine.Audio;

namespace Members.KJS._01.Scripts
{
    [DisallowMultipleComponent, RequireComponent(typeof(SoundManager))]
    public sealed class GameplayMusic : MonoBehaviour
    {
        [System.Serializable]
        private struct BossTheme
        {
            public GameObject prefab;
            public SoundClipSO track;
        }

        [SerializeField] private AudioMixerGroup bgmGroup;
        [SerializeField] private SoundClipSO[] exploration;
        [SerializeField] private BossTheme[] bosses;
        [SerializeField, Min(.1f)] private float transition = .75f;

        private BossRoom[] _rooms;
        private AudioSource _field, _battle;
        private int _index;
        private float _mix, _fieldGain, _battleGain;
        private bool _fighting, _paused;

        private void Start()
        {
            // MapGenerator builds the rooms in Awake. Other scenes share this prefab.
            if (!FindFirstObjectByType<MapGenerator>() || exploration.Length == 0) return;
            _rooms = FindObjectsByType<BossRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var room in _rooms)
            {
                room.OnSummoned += BeginBattle;
                room.OnCleared += EndBattle;
            }

            _field = MakeSource(false);
            _battle = MakeSource(true);
            PlayField();
        }

        private AudioSource MakeSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = bgmGroup;
            source.loop = loop;
            source.volume = 0f;
            source.priority = 32;
            return source;
        }

        private void PlayField()
        {
            var track = exploration[_index];
            _fieldGain = 0f;
            _field.volume = 0f;
            _field.clip = track.Clip;
            _field.Play();
        }

        private void BeginBattle(GameObject prefab)
        {
            foreach (var theme in bosses)
            {
                if (theme.prefab != prefab || !theme.track || !theme.track.Clip) continue;
                _fighting = true;
                _battleGain = theme.track.Volume;
                _battle.volume = 0f;
                _battle.clip = theme.track.Clip;
                _battle.Play();
                return;
            }
        }

        private void EndBattle()
        {
            _fighting = false;
            if (!_paused) return;
            _field.UnPause();
            _paused = false;
        }

        private void Update()
        {
            if (!_field || AudioListener.pause) return;
            float dt = Time.unscaledDeltaTime;
            _mix = Mathf.MoveTowards(_mix, _fighting ? 1f : 0f, dt / transition);
            _battle.volume = _battleGain * _mix;
            if (!_fighting && _mix <= 0f && _battle.clip)
            {
                _battle.Stop();
                _battle.clip = null;
            }

            if (_paused) return;
            if (!_field.isPlaying && _field.clip.loadState == AudioDataLoadState.Loaded)
            {
                _index = (_index + 1) % exploration.Length;
                PlayField();
            }
            _fieldGain = Mathf.MoveTowards(_fieldGain, 1f, dt / 1.5f);
            float remaining = Mathf.Clamp01((_field.clip.length - _field.time) / 1.5f);
            _field.volume = exploration[_index].Volume * Mathf.Min(_fieldGain, remaining) * (1f - _mix);
            if (_mix >= 1f)
            {
                _field.Pause();
                _paused = true;
            }
        }

        private void OnDestroy()
        {
            if (_rooms == null) return;
            foreach (var room in _rooms)
            {
                if (!room) continue;
                room.OnSummoned -= BeginBattle;
                room.OnCleared -= EndBattle;
            }
        }
    }
}
