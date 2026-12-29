using UnityEngine;

namespace _LumenLib.SoundSystem.Runtime
{
    [CreateAssetMenu(fileName = "SoundClip", menuName = "Lib/Sound/Sound Clip")]
    public class SoundClipSO : ScriptableObject
    {
        [field: SerializeField] public SoundType Type { get; private set; } = SoundType.SFX;
        [field: SerializeField] public AudioClip Clip { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float Volume { get; private set; } = 1f;
        [field: SerializeField, Range(0.1f, 3f)] public float Pitch { get; private set; } = 1f;
        [field: SerializeField] public bool RandomizePitch { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float RandomPitchRange { get; private set; } = 0.1f;
        [field: SerializeField, Min(0f)] public float StartTime { get; private set; }
        [field: SerializeField, Min(0f)] public float EndTime { get; private set; }
        [field: Tooltip("멈출 때까지 반복한다. BGM은 켜지 않아도 반복한다")]
        [field: SerializeField] public bool Loop { get; private set; }

        public float GetPitch()
        {
            if (!RandomizePitch)
                return Pitch;

            return Mathf.Clamp(Pitch + Random.Range(-RandomPitchRange, RandomPitchRange), 0.1f, 3f);
        }
    }
}
