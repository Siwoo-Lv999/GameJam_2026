using _LumenLib.SoundSystem.Runtime;
using Members.PSW._01.Code.BossSystem;
using Members.PSW._01.Code.MapSystem;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    // Select tracks only. SoundManager owns playback, pooling and scene fades.
    [DisallowMultipleComponent, RequireComponent(typeof(SoundManager))]
    public sealed class GameplayMusic : MonoBehaviour
    {
        [System.Serializable]
        private struct BossTheme
        {
            public GameObject prefab;
            public SoundClipSO track;
        }

        [SerializeField] private SoundClipSO[] exploration;
        [SerializeField] private BossTheme[] bosses;
        [SerializeField, Min(.1f)] private float transition = .75f;

        private BossRoom[] _rooms;
        private SoundManager _sound;
        private int _index;
        private float _resumeAt;

        private void Awake() => _sound = GetComponent<SoundManager>();

        // MapGenerator creates the rooms in Awake, including restored maps.
        private void Start()
        {
            if (!FindFirstObjectByType<MapGenerator>()) return;
            _rooms = FindObjectsByType<BossRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var room in _rooms)
                room.OnSummoned += AssignTheme;
        }

        private void AssignTheme(GameObject prefab, Boss boss)
        {
            foreach (var theme in bosses)
            {
                if (theme.prefab != prefab || !theme.track || !theme.track.Clip) continue;
                // Boss.Start plays this once, after the room has configured the instance.
                boss.SetBattleMusic(theme.track);
                return;
            }
        }

        public bool TryPlayExploration()
        {
            if (!isActiveAndEnabled || exploration == null || exploration.Length == 0) return false;
            var track = exploration[_index];
            if (!track || !track.Clip) return false;
            _sound.Play(track);
            if (_resumeAt > 0f) _sound.BgmTime = _resumeAt;
            return true;
        }

        private void Update()
        {
            if (_rooms == null || exploration == null || exploration.Length == 0) return;
            var track = exploration[_index];
            if (!track || _sound.CurrentBgm != track || AudioListener.pause) return;

            _resumeAt = _sound.BgmTime;
            if (exploration.Length < 2 || track.Clip.length - _resumeAt > transition) return;
            int next = (_index + 1) % exploration.Length;
            if (!exploration[next] || !exploration[next].Clip) return;
            _sound.FadeOutBGM(transition);
            _index = next;
            _resumeAt = 0f;
            TryPlayExploration();
        }

        private void OnDestroy()
        {
            if (_rooms == null) return;
            foreach (var room in _rooms)
                if (room) room.OnSummoned -= AssignTheme;
        }
    }
}
