using _LumenLib.ServiceLocatorSystem;
using _LumenLib.SoundSystem.Runtime;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [DisallowMultipleComponent]
    internal sealed class EnemySfx : MonoBehaviour
    {
        internal enum Cue { LightHit, HeavyHit, Death, Dash, Landing, Shot, Pop, Parry, Charge, Whip, Suction }

        // Limit dense volleys across enemies as well as within a single attack.
        private static readonly float[] Intervals = { .05f, .05f, .075f, .08f, .1f, .075f, .13f, .05f, .22f, .09f, .25f };
        private readonly float[] _next = new float[Intervals.Length];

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
            _ => null
        };

        public static void Play(Cue cue, Vector3 position)
        {
            if (!ServiceLocator.TryGet<SoundManager>(out var sound) || !sound ||
                !sound.TryGetComponent<EnemySfx>(out var bank)) return;

            int i = (int)cue;
            if (Time.unscaledTime < bank._next[i]) return;

            // The shared SFX player is 2D. Ignore distant attacks in adjacent rooms.
            Camera camera = Camera.main;
            if (camera)
            {
                Vector3 p = camera.WorldToViewportPoint(position);
                if (p.z < 0 || p.x < -.1f || p.x > 1.1f || p.y < -.1f || p.y > 1.1f) return;
            }
            bank._next[i] = Time.unscaledTime + Intervals[i];
            sound.Play(bank.GetClip(cue));
        }
    }
}
