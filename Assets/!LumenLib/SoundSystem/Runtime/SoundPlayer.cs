using System;
using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;
using UnityEngine.Audio;

namespace _LumenLib.SoundSystem.Runtime
{
    [RequireComponent(typeof(AudioSource))]
    public class SoundPlayer : PoolingObject
    {
        private AudioSource _source;
        private float _startTime;
        private float _endTime;
        private bool _loop;

        private static event Action StopAllRequested;

        public static void StopAll() => StopAllRequested?.Invoke();

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
        }

        private void OnEnable() => StopAllRequested += ReturnToPool;

        private void OnDisable() => StopAllRequested -= ReturnToPool;

        public override void Init() { }

        public void Play(SoundClipSO data, AudioMixerGroup group)
        {
            AudioClip clip = data.Clip;

            _source.clip = clip;
            _source.volume = data.Volume;
            _source.outputAudioMixerGroup = group;
            _loop = data.Type == SoundType.BGM;
            _source.loop = _loop;
            _source.pitch = data.GetPitch();
            _startTime = Mathf.Clamp(data.StartTime, 0f, clip.length);
            _endTime = data.EndTime > _startTime ? Mathf.Min(data.EndTime, clip.length) : clip.length;
            _source.time = _startTime;
            _source.Play();
        }

        private void Update()
        {
            if (_loop)
            {
                if (_source.time >= _endTime || _source.time < _startTime)
                    _source.time = _startTime;

                return;
            }

            if (!_source.isPlaying || _source.time >= _endTime)
                ReturnToPool();
        }

        public override void OnPush()
        {
            _source.Stop();
            _source.clip = null;
        }
    }
}
