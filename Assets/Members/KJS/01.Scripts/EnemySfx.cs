using System.Collections.Generic;
using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [DisallowMultipleComponent]
    internal sealed class EnemySfx : MonoBehaviour
    {
        internal enum Cue { LightHit, HeavyHit, Death, Dash, Landing, Shot, Pop, Parry, Charge, Whip, Suction,
            Stretch, Water, Burst, Web, Spin, Block, Split }

        // Limit dense volleys across enemies as well as within a single attack.
        private static readonly float[] Intervals = { .05f, .05f, .075f, .08f, .1f, .075f, .13f, .05f, .22f, .09f, .25f,
            .08f, .1f, .1f, .1f, .1f, .05f, .1f };
        private const float LoopFade = .12f;
        private const float PauseDelay = .2f;
        private readonly float[] _next = new float[Intervals.Length];

        // SoundManager.Stop silences every copy of a clip, so enemies share one loop and the last one ends it.
        private readonly Dictionary<Cue, HashSet<object>> _loops = new();
        private float _pausedTime;
        private bool _paused;

        [SerializeField] private SoundClipSO[] lightHits;
        [SerializeField] private SoundClipSO heavyHit;
        [SerializeField] private SoundClipSO death;
        [SerializeField] private SoundClipSO dash;
        [SerializeField] private SoundClipSO landing;
        [SerializeField] private SoundClipSO shot;
        [SerializeField] private SoundClipSO pop;
        [SerializeField] private SoundClipSO parry;
        [SerializeField] private SoundClipSO charge;
        [SerializeField] private SoundClipSO whip;
        [SerializeField] private SoundClipSO suction;
        [SerializeField] private SoundClipSO stretch;
        [SerializeField] private SoundClipSO water;
        [SerializeField] private SoundClipSO burst;
        [SerializeField] private SoundClipSO web;
        [SerializeField] private SoundClipSO spin;
        [SerializeField] private SoundClipSO block;
        [SerializeField] private SoundClipSO split;

        private int _lastHit = -1;

        private SoundClipSO NextLightHit()
        {
            if (lightHits == null || lightHits.Length == 0) return null;
            int count = lightHits.Length;
            if (_lastHit < 0 || _lastHit >= count)
                _lastHit = Random.Range(0, count);
            else if (count > 1)
                _lastHit = (_lastHit + Random.Range(1, count)) % count;

            return lightHits[_lastHit];
        }

        private SoundClipSO GetClip(Cue cue) => cue switch
        {
            Cue.LightHit => NextLightHit(),
            Cue.HeavyHit => heavyHit,
            Cue.Death => death,
            Cue.Dash => dash,
            Cue.Landing => landing,
            Cue.Shot => shot,
            Cue.Pop => pop,
            Cue.Parry => parry,
            Cue.Charge => charge,
            Cue.Whip => whip,
            Cue.Suction => suction,
            Cue.Stretch => stretch,
            Cue.Water => water,
            Cue.Burst => burst,
            Cue.Web => web,
            Cue.Spin => spin,
            Cue.Block => block,
            Cue.Split => split,
            _ => null
        };

        public static void Play(Cue cue, Vector3 position)
        {
            if (!TryGetBank(out var sound, out var bank)) return;

            int i = (int)cue;
            if (Time.unscaledTime < bank._next[i] || !IsOnScreen(position)) return;

            bank._next[i] = Time.unscaledTime + Intervals[i];
            sound.Play(bank.GetClip(cue));
        }

        /// <summary>Plays a looping cue until every owner has called StopLoop.</summary>
        public static void PlayLoop(Cue cue, Vector3 position, object owner)
        {
            if (!TryGetBank(out var sound, out var bank) || !IsOnScreen(position)) return;

            if (!bank._loops.TryGetValue(cue, out var owners))
                bank._loops[cue] = owners = new HashSet<object>();
            if (owners.Add(owner) && owners.Count == 1 && !bank._paused)
                sound.Play(bank.GetClip(cue));
        }

        /// <summary>Safe to call even if the owner never started the loop.</summary>
        public static void StopLoop(Cue cue, object owner)
        {
            if (!TryGetBank(out var sound, out var bank)) return;

            if (bank._loops.TryGetValue(cue, out var owners) && owners.Remove(owner) && owners.Count == 0)
                sound.Stop(bank.GetClip(cue), LoopFade);
        }

        // Attacks freeze behind the pause menu, so their loops go quiet too. Short hit stops are ignored.
        private void Update()
        {
            _pausedTime = Time.timeScale > 0f ? 0f : _pausedTime + Time.unscaledDeltaTime;
            bool paused = _pausedTime >= PauseDelay;
            if (paused == _paused) return;

            _paused = paused;
            if (!TryGetComponent<SoundManager>(out var sound)) return;
            foreach (var loop in _loops)
            {
                if (loop.Value.Count == 0) continue;
                if (paused) sound.Stop(GetClip(loop.Key), LoopFade);
                else sound.Play(GetClip(loop.Key));
            }
        }

        private static bool TryGetBank(out SoundManager sound, out EnemySfx bank)
        {
            bank = null;
            return ServiceLocator.TryGet(out sound) && sound && sound.TryGetComponent(out bank);
        }

        // The shared SFX player is 2D. Ignore distant attacks in adjacent rooms.
        private static bool IsOnScreen(Vector3 position)
        {
            Camera camera = Camera.main;
            if (!camera) return true;

            Vector3 p = camera.WorldToViewportPoint(position);
            return p.z >= 0 && p.x >= -.1f && p.x <= 1.1f && p.y >= -.1f && p.y <= 1.1f;
        }
    }
}
